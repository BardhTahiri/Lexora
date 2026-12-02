using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Infrastructure.Persistence;

public class MatterTaskStore : IMatterTaskStore
{
    private readonly WorkspaceDb db;
    public MatterTaskStore(WorkspaceDb db) { this.db = db; }

    public async Task<List<MatterTaskDetails>?> ListAsync(Guid matterId, int offset, int limit, CancellationToken ct)
    {
        if (!await db.Matters.AnyAsync(m => m.Id == matterId && m.ArchivedAt == null, ct)) return null;
        return await db.MatterTasks.AsNoTracking().Where(t => t.MatterId == matterId)
            .OrderByDescending(t => t.CreatedAt).ThenBy(t => t.Id).Skip(offset).Take(limit)
            .Select(t => new MatterTaskDetails { Id = t.Id, Title = t.Title, DueDate = t.DueDate, CompletedAt = t.CompletedAt })
            .ToListAsync(ct);
    }

    // Serialize task writes with archiving the parent, so an archived matter stays read-only.
    private async Task<bool> LockActiveMatterAsync(Guid id, CancellationToken ct)
    {
        var rows = await db.Matters.FromSqlInterpolated(
            $"SELECT * FROM \"Matters\" WHERE \"Id\" = {id} AND \"ArchivedAt\" IS NULL FOR UPDATE")
            .AsNoTracking().ToListAsync(ct);
        return rows.Count == 1;
    }

    public async Task<bool> AddAsync(MatterTask task, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (!await LockActiveMatterAsync(task.MatterId, ct)) return false;
        db.MatterTasks.Add(task);
        db.MatterActivities.Add(new MatterActivity(task.MatterId, "task-added", task.CreatedAt, task.Title));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    public async Task<bool> SetCompletedAsync(Guid matterId, Guid id, bool completed, DateTimeOffset now, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (!await LockActiveMatterAsync(matterId, ct)) return false;
        var task = await db.MatterTasks.SingleOrDefaultAsync(t => t.Id == id && t.MatterId == matterId, ct);
        if (task is null) return false;
        if (task.CompletedAt.HasValue == completed) return true;
        task.SetCompleted(completed, now);
        db.MatterActivities.Add(new MatterActivity(matterId, completed ? "task-completed" : "task-reopened", now, task.Title));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }
}
