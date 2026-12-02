using Lexora.Application.Interfaces;
using Lexora.Domain.Matters;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
namespace Lexora.Infrastructure.Persistence;

public class SignatureRequestStore : ISignatureRequestStore
{
    private readonly WorkspaceDb db;
    private readonly IDataProtector protector;
    public SignatureRequestStore(WorkspaceDb db, IDataProtectionProvider protection)
    { this.db = db; protector = protection.CreateProtector("Lexora.SignatureEmailOutbox.v1"); }
    private async Task<bool> LockMatter(Guid id, CancellationToken ct) => (await db.Matters.FromSqlInterpolated($"SELECT * FROM \"Matters\" WHERE \"Id\" = {id} AND \"ArchivedAt\" IS NULL FOR UPDATE").AsNoTracking().ToListAsync(ct)).Count == 1;
    public async Task<int> CreateAsync(SignatureRequest request, string token, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (!await LockMatter(request.MatterId, ct) || !await db.Documents.AnyAsync(d => d.Id == request.DocumentId && d.MatterId == request.MatterId, ct)) return 404;
        if (await db.SignedRecords.AnyAsync(r => r.DocumentId == request.DocumentId, ct)) return 409;
        if (await db.SignatureRequests.AnyAsync(r => r.DocumentId == request.DocumentId && r.RevokedAt == null && r.ExpiresAt > request.CreatedAt, ct)) return 409;
        db.SignatureRequests.Add(request);
        db.MatterActivities.Add(new MatterActivity(request.MatterId, "signature-requested", request.CreatedAt));
        db.EmailOutbox.Add(new EmailOutbox { SignatureRequestId = request.Id, EncryptedToken = protector.Protect(token), CreatedAt = request.CreatedAt });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return 201;
    }
    public async Task<List<SignatureRequest>?> ListAsync(Guid matterId, Guid documentId, CancellationToken ct)
    {
        if (!await db.Documents.AnyAsync(d => d.Id == documentId && d.MatterId == matterId && db.Matters.Any(m => m.Id == matterId && m.ArchivedAt == null), ct)) return null;
        return await db.SignatureRequests.AsNoTracking().Where(r => r.MatterId == matterId && r.DocumentId == documentId).OrderByDescending(r => r.CreatedAt).ThenBy(r => r.Id).Take(25).ToListAsync(ct);
    }
    public async Task<bool> RevokeAsync(Guid matterId, Guid documentId, Guid id, DateTimeOffset now, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (!await LockMatter(matterId, ct)) return false;
        var request = await db.SignatureRequests.SingleOrDefaultAsync(r => r.Id == id && r.MatterId == matterId && r.DocumentId == documentId, ct);
        if (request is null) return false;
        if (request.SignedAt is null && request.RevokedAt is null)
        {
            request.RevokedAt = now;
            db.MatterActivities.Add(new MatterActivity(matterId, "signature-revoked", now));
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }
    public Task<SignedRecord?> SignedAsync(Guid matterId, Guid documentId, Guid id, CancellationToken ct) =>
        db.SignedRecords.AsNoTracking().Where(r => r.MatterId == matterId && r.DocumentId == documentId &&
            r.SignatureRequestId == id && db.Matters.Any(m => m.Id == matterId && m.ArchivedAt == null))
            .SingleOrDefaultAsync(ct);
}
