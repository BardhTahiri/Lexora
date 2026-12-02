using System.Data;
using System.Linq.Expressions;
using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;
using Lexora.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Infrastructure.Dashboard;

public class DashboardReader : IDashboardStore
{
    private readonly WorkspaceDb db;

    public DashboardReader(WorkspaceDb db)
    {
        this.db = db;
    }

    internal static readonly Expression<Func<Matter, MatterSummary>> Summary = m => new MatterSummary
    {
        Id = m.Id, Reference = m.Reference, Title = m.Title, Client = m.Client.Name,
        Practice = m.Practice, Summary = m.Summary, Status = m.Status, Priority = m.Priority,
        OpenedAt = m.OpenedAt, Deadline = m.Deadline
    };

    public async Task<WorkspaceDashboard> ReadAsync(DashboardQuery query, CancellationToken cancellationToken)
    {
        // Execute the service's query rules in SQL, using one consistent database snapshot.
        await using var snapshot = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);
        var matters = db.Matters.AsNoTracking().Where(m => m.ArchivedAt == null);
        var active = matters.Where(m => m.Status != query.ExcludedStatus);
        var upcoming = active.Where(m => m.Deadline >= query.Today);
        var result = new WorkspaceDashboard
        {
            AsOf = query.Today,
            OpenMatters = await active.CountAsync(cancellationToken),
            Clients = await db.Clients.CountAsync(cancellationToken),
            DueInSevenDays = await upcoming.CountAsync(m => m.Deadline < query.DueBefore, cancellationToken),
            RecentMatters = await matters.OrderByDescending(m => m.OpenedAt).ThenBy(m => m.Reference)
                .Take(query.RecentLimit).Select(Summary).ToListAsync(cancellationToken),
            UpcomingDeadlines = await upcoming.OrderBy(m => m.Deadline).ThenBy(m => m.Reference)
                .Take(query.UpcomingLimit).Select(Summary).ToListAsync(cancellationToken),
            PendingActions = await PendingActionsAsync(active, query.AsOf, cancellationToken)
        };
        await snapshot.CommitAsync(cancellationToken);
        return result;
    }

    private async Task<PendingActionGroup[]> PendingActionsAsync(IQueryable<Matter> active, DateTimeOffset now, CancellationToken ct)
    {
        var uploads = from request in db.UploadRequests.AsNoTracking()
                      join matter in active on request.MatterId equals matter.Id
                      select new { Request = request, Matter = matter };
        var reviews = uploads.Where(x => x.Request.DocumentId != null && x.Request.ReviewedAt == null)
            .OrderBy(x => x.Request.CreatedAt).ThenBy(x => x.Request.Id)
            .Select(x => new PendingActionItem { Id = x.Request.Id, MatterId = x.Matter.Id,
                MatterTitle = x.Matter.Title, Label = x.Request.Label });
        var awaitingUpload = uploads.Where(x => x.Request.DocumentId == null && x.Request.RevokedAt == null && x.Request.ExpiresAt > now)
            .OrderBy(x => x.Request.ExpiresAt).ThenBy(x => x.Request.Id)
            .Select(x => new PendingActionItem { Id = x.Request.Id, MatterId = x.Matter.Id,
                MatterTitle = x.Matter.Title, Label = x.Request.Label, ExpiresAt = x.Request.ExpiresAt });
        var signatures = from request in db.SignatureRequests.AsNoTracking()
                         join matter in active on request.MatterId equals matter.Id
                         join document in db.Documents on request.DocumentId equals document.Id
                         where request.SignedAt == null && request.RevokedAt == null && request.ExpiresAt > now
                         orderby request.ExpiresAt, request.Id
                         select new PendingActionItem { Id = request.Id, MatterId = matter.Id,
                             MatterTitle = matter.Title, Label = document.Name, ExpiresAt = request.ExpiresAt };
        var tasks = from task in db.MatterTasks.AsNoTracking()
                    join matter in active on task.MatterId equals matter.Id
                    where task.CompletedAt == null
                    orderby task.DueDate == null, task.DueDate, task.CreatedAt, task.Id
                    select new PendingActionItem { Id = task.Id, MatterId = matter.Id,
                        MatterTitle = matter.Title, Label = task.Title, DueDate = task.DueDate };

        return [await GroupAsync("review", reviews, ct), await GroupAsync("upload", awaitingUpload, ct),
            await GroupAsync("signature", signatures, ct), await GroupAsync("task", tasks, ct)];
    }

    private static async Task<PendingActionGroup> GroupAsync(string kind, IQueryable<PendingActionItem> items, CancellationToken ct)
    {
        var count = await items.CountAsync(ct);
        return new PendingActionGroup { Kind = kind, Count = count, Items = await items.Take(5).ToListAsync(ct) };
    }
}
