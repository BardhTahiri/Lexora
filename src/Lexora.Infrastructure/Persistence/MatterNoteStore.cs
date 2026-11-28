using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Infrastructure.Persistence;

public class MatterNoteStore : IMatterNoteStore
{
    private readonly WorkspaceDb db;
    public MatterNoteStore(WorkspaceDb db) { this.db = db; }

    public async Task<List<MatterNoteDetails>?> ListAsync(Guid matterId, int offset, int limit, CancellationToken ct)
    {
        if (!await db.Matters.AnyAsync(m => m.Id == matterId && m.ArchivedAt == null, ct)) return null;
        return await db.MatterNotes.AsNoTracking().Where(n => n.MatterId == matterId)
            .OrderByDescending(n => n.CreatedAt).ThenBy(n => n.Id).Skip(offset).Take(limit)
            .Select(n => new MatterNoteDetails { Id = n.Id, Body = n.Body, AuthorName = n.AuthorName, CreatedAt = n.CreatedAt })
            .ToListAsync(ct);
    }

    public async Task<bool> AddAsync(MatterNote note, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Archive updates this same row, so a note cannot be inserted after archival wins the lock.
        var active = await db.Matters.FromSqlInterpolated(
            $"SELECT * FROM \"Matters\" WHERE \"Id\" = {note.MatterId} AND \"ArchivedAt\" IS NULL FOR UPDATE")
            .AsNoTracking().ToListAsync(ct);
        if (active.Count == 0) return false;
        db.MatterNotes.Add(note);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }
}
