using Lexora.Application.Interfaces;
using Lexora.Domain.Matters;
using Lexora.Domain.DTOs;
using Lexora.Infrastructure.Dashboard;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Infrastructure.Persistence;

public class MatterStore : IMatterStore
{
    private readonly WorkspaceDb db;

    public MatterStore(WorkspaceDb db)
    {
        this.db = db;
    }

    public Task<List<MatterSummary>> SearchAsync(MatterSearch query, int offset, int limit, CancellationToken ct)
    {
        var rows = db.Matters.AsNoTracking().Where(m => m.ArchivedAt == null);
        if (query.Status.HasValue) rows = rows.Where(m => m.Status == query.Status.Value);
        if (query.Priority.HasValue) rows = rows.Where(m => m.Priority == query.Priority.Value);
        var term = query.Search?.Trim() ?? "";
        if (term.Length > 0)
        {
            var text = term.ToLowerInvariant();
            rows = rows.Where(m => m.Title.ToLower().Contains(text) || m.Reference.ToLower().Contains(text)
                || m.Client.Name.ToLower().Contains(text));
        }
        var ordered = query.Sort switch
        {
            MatterSort.Title => rows.OrderBy(m => m.Title),
            MatterSort.Oldest => rows.OrderBy(m => m.OpenedAt),
            MatterSort.Deadline => rows.OrderBy(m => m.Deadline == null).ThenBy(m => m.Deadline),
            _ => rows.OrderByDescending(m => m.OpenedAt),
        };
        return ordered.ThenBy(m => m.Reference)
            .Skip(offset).Take(limit).Select(DashboardReader.Summary).ToListAsync(ct);
    }

    public Task<MatterSummary?> GetSummaryAsync(Guid id, CancellationToken ct) =>
        db.Matters.AsNoTracking().Where(m => m.Id == id && m.ArchivedAt == null)
            .Select(DashboardReader.Summary).SingleOrDefaultAsync(ct);

    public async Task AddAsync(Matter matter, CancellationToken ct)
    {
        db.Matters.Add(matter);
        await db.SaveChangesAsync(ct);
    }

    public Task<Matter?> FindAsync(Guid id, CancellationToken ct) =>
        db.Matters.SingleOrDefaultAsync(m => m.Id == id && m.ArchivedAt == null, ct);

    public async Task<bool> SaveAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); return true; }
        catch (DbUpdateConcurrencyException) { return false; }
    }

    public async Task<bool> ArchiveAsync(Guid id, DateTimeOffset now, CancellationToken ct)
    {
        var matter = db.Matters.Where(m => m.Id == id);
        var changed = await matter.Where(m => m.ArchivedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(m => m.ArchivedAt, now), ct);
        return changed == 1 || await matter.AnyAsync(ct);
    }
}
