using Lexora.Application.Interfaces;
using Lexora.Domain.Matters;
using Microsoft.EntityFrameworkCore;
namespace Lexora.Infrastructure.Persistence;

public class PublicSignatureStore : IPublicSignatureStore
{
    private readonly WorkspaceDb db;
    public PublicSignatureStore(WorkspaceDb db) { this.db = db; }
    public async Task<(SignatureRequest Request, string DocumentName, int Version, byte[]? Content)?> FindAsync(
        string hash, DateTimeOffset now, bool includeContent, CancellationToken ct)
    {
        var row = await (from r in db.SignatureRequests.AsNoTracking()
            join d in db.Documents.AsNoTracking() on r.DocumentId equals d.Id
            join m in db.Matters.AsNoTracking() on r.MatterId equals m.Id
            where r.TokenHash == hash && r.RevokedAt == null && r.ExpiresAt > now
                && d.MatterId == r.MatterId && m.ArchivedAt == null
            select new { Request = r, DocumentName = d.Name, d.Version, Content = includeContent ? d.Content : null })
            .SingleOrDefaultAsync(ct);
        return row is null ? null : (row.Request, row.DocumentName, row.Version, row.Content);
    }

    public async Task<(SignatureRequest Request, string DocumentName, int Version, byte[] Content)?> DownloadAsync(
        string hash, DateTimeOffset now, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var requests = await db.SignatureRequests.FromSqlInterpolated($"""
            SELECT r.* FROM "SignatureRequests" r
            JOIN "Matters" m ON m."Id" = r."MatterId"
            WHERE r."TokenHash" = {hash} AND r."RevokedAt" IS NULL
              AND r."ExpiresAt" > {now} AND m."ArchivedAt" IS NULL
            FOR UPDATE OF r, m
            """).ToListAsync(ct);
        var request = requests.SingleOrDefault();
        if (request is null) return null;
        var document = await db.Documents.AsNoTracking().SingleOrDefaultAsync(
            d => d.Id == request.DocumentId && d.MatterId == request.MatterId, ct);
        if (document is null) return null;
        request.ViewedAt ??= now;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return (request, document.Name, document.Version, document.Content);
    }
}
