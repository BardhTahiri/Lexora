using System.Data;
using System.Linq.Expressions;
using Lexora.Application.Dashboard;
using Lexora.Domain.Matters;
using Lexora.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Infrastructure.Dashboard;

public sealed class DashboardReader(WorkspaceDb db) : IDashboardReader
{
    private static readonly Expression<Func<Matter, MatterSummary>> Summary = m => new(
        m.Id, m.Reference, m.Title, m.Client.Name, m.Practice, m.Summary, m.Status, m.Priority, m.OpenedAt, m.Deadline);

    public async Task<WorkspaceDashboard> ReadAsync(DateOnly today, CancellationToken cancellationToken)
    {
        // Counts and rows must describe the same snapshot while other admins work.
        await using var snapshot = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);
        var matters = db.Matters.AsNoTracking();
        var active = matters.Where(m => m.Status != MatterStatus.Closed);
        var upcoming = active.Where(m => m.Deadline >= today);
        var end = today.AddDays(7);
        var result = new WorkspaceDashboard(today,
            await active.CountAsync(cancellationToken),
            await db.Clients.CountAsync(cancellationToken),
            await upcoming.CountAsync(m => m.Deadline < end, cancellationToken),
            await matters.OrderByDescending(m => m.OpenedAt).ThenBy(m => m.Reference)
                .Take(6).Select(Summary).ToListAsync(cancellationToken),
            await upcoming.OrderBy(m => m.Deadline).ThenBy(m => m.Reference)
                .Take(4).Select(Summary).ToListAsync(cancellationToken));
        await snapshot.CommitAsync(cancellationToken);
        return result;
    }
}
