using Lexora.Application.Interfaces;
using Lexora.Domain.Matters;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Infrastructure.Persistence;

public class UploadRequestStore(WorkspaceDb db) : IUploadRequestStore
{
    public async Task<bool> CreateAsync(UploadRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (!await LockMatterAsync(request.MatterId, ct)) return false;
        db.UploadRequests.Add(request);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<List<UploadRequest>?> ListAsync(Guid matterId, int offset, CancellationToken ct)
    {
        if (!await db.Matters.AnyAsync(m => m.Id == matterId && m.ArchivedAt == null, ct)) return null;
        return await db.UploadRequests.AsNoTracking().Where(r => r.MatterId == matterId)
            .OrderByDescending(r => r.CreatedAt).ThenBy(r => r.Id).Skip(offset).Take(26).ToListAsync(ct);
    }

    public async Task<bool> RevokeAsync(Guid matterId, Guid id, DateTimeOffset now, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (!await LockMatterAsync(matterId, ct)) return false;
        var row = await db.UploadRequests.SingleOrDefaultAsync(r => r.MatterId == matterId && r.Id == id, ct);
        if (row is null) return false;
        if (row.DocumentId is null) row.RevokedAt ??= now;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public Task<UploadRequest?> FindAsync(string hash, DateTimeOffset now, CancellationToken ct) =>
        db.UploadRequests.AsNoTracking().SingleOrDefaultAsync(r => r.TokenHash == hash &&
            r.ExpiresAt > now && r.RevokedAt == null && r.DocumentId == null &&
            db.Matters.Any(m => m.Id == r.MatterId && m.ArchivedAt == null), ct);

    public async Task<int> ReviewAsync(Guid matterId, Guid id, DateTimeOffset now, UploadRequest? correction, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (!await LockMatterAsync(matterId, ct)) return 404;
        var request = await db.UploadRequests.SingleOrDefaultAsync(r => r.MatterId == matterId && r.Id == id, ct);
        if (request is null) return 404;
        if (request.DocumentId is null || request.ReviewedAt != null) return 409;
        request.ReviewedAt = now;
        request.CorrectionRequested = correction != null;
        if (correction != null)
        {
            correction.Label = request.Label;
            db.UploadRequests.Add(correction);
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return correction is null ? 204 : 201;
    }

    public async Task<bool> SubmitAsync(string hash, MatterDocument document, TimeProvider clock, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var candidate = await FindAsync(hash, clock.GetUtcNow(), ct);
        if (candidate is null || !await LockMatterAsync(candidate.MatterId, ct)) return false;
        var now = clock.GetUtcNow();
        var request = await db.UploadRequests.SingleOrDefaultAsync(r => r.Id == candidate.Id &&
            r.ExpiresAt > now && r.RevokedAt == null && r.DocumentId == null, ct);
        if (request is null) return false;

        document.MatterId = request.MatterId;
        document.CreatedAt = now;
        db.Documents.Add(document);
        request.DocumentId = document.Id;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    private async Task<bool> LockMatterAsync(Guid matterId, CancellationToken ct)
    {
        var rows = await db.Matters.FromSqlInterpolated(
            $"SELECT * FROM \"Matters\" WHERE \"Id\" = {matterId} AND \"ArchivedAt\" IS NULL FOR UPDATE").AsNoTracking().ToListAsync(ct);
        return rows.Count == 1;
    }
}
