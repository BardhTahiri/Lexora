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
                .Take(query.UpcomingLimit).Select(Summary).ToListAsync(cancellationToken)
        };
        await snapshot.CommitAsync(cancellationToken);
        return result;
    }
}
