using Lexora.Application.Interfaces;
using Lexora.Domain.Matters;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
namespace Lexora.Infrastructure.Persistence;

public class PublicSignatureStore : IPublicSignatureStore
{
    private readonly WorkspaceDb db;
    private readonly ISignedPdfBuilder builder;
    public PublicSignatureStore(WorkspaceDb db, ISignedPdfBuilder builder) { this.db = db; this.builder = builder; }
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

    public async Task<int> StartAsync(string hash, DateTimeOffset now, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var request = await LockActiveRequest(hash, now, ct);
        if (request is null || request.ViewedAt is null ||
            await db.SignedRecords.AnyAsync(r => r.DocumentId == request.DocumentId, ct)) return 404;
        request.StartedAt ??= now;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return 204;
    }

    public async Task<int> CompleteAsync(string hash, string signerName, string typedSignature, DateTimeOffset now, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var request = await LockActiveRequest(hash, now, ct);
        if (request is null) return 404;
        if (await db.SignedRecords.AnyAsync(r => r.DocumentId == request.DocumentId, ct)) return 409;
        if (request.StartedAt is null || !string.Equals(signerName, request.SignerName, StringComparison.OrdinalIgnoreCase)) return 400;
        var document = await db.Documents.AsNoTracking().SingleAsync(d => d.Id == request.DocumentId && d.MatterId == request.MatterId, ct);
        var signed = builder.Build(document.Content, signerName, typedSignature, now, document.Sha256);
        db.SignedRecords.Add(new SignedRecord
        {
            SignatureRequestId = request.Id, MatterId = request.MatterId, DocumentId = document.Id,
            SignerName = signerName, TypedSignature = typedSignature, SignedAt = now,
            OriginalSha256 = document.Sha256, SignedSha256 = Convert.ToHexString(SHA256.HashData(signed)), Content = signed
        });
        request.SignedAt = now;
        db.MatterActivities.Add(new MatterActivity(request.MatterId, "client-signed", now, document.Name));
        db.AdminNotifications.Add(new AdminNotification
        {
            MatterId = request.MatterId, SourceId = request.Id, Kind = "client-signed", CreatedAt = now
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return 204;
    }

    private async Task<SignatureRequest?> LockActiveRequest(string hash, DateTimeOffset now, CancellationToken ct)
    {
        var rows = await db.SignatureRequests.FromSqlInterpolated($"""
            SELECT r.* FROM "SignatureRequests" r
            JOIN "Matters" m ON m."Id" = r."MatterId"
            WHERE r."TokenHash" = {hash} AND r."RevokedAt" IS NULL
              AND r."ExpiresAt" > {now} AND m."ArchivedAt" IS NULL
            FOR UPDATE OF r, m
            """).ToListAsync(ct);
        return rows.SingleOrDefault();
    }
}
