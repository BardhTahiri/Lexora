using System.Security.Cryptography;
using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Infrastructure.Persistence;

public class AdminSignatureStore : IAdminSignatureStore
{
    private readonly WorkspaceDb db;
    private readonly ISignedPdfBuilder pdf;

    public AdminSignatureStore(WorkspaceDb db, ISignedPdfBuilder pdf)
    { this.db = db; this.pdf = pdf; }

    public async Task<int> SignAsync(Guid matterId, Guid documentId, Guid adminUserId, string signerName, string typedSignature,
        DateTimeOffset now, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var active = await db.Matters.FromSqlInterpolated(
            $"SELECT * FROM \"Matters\" WHERE \"Id\" = {matterId} AND \"ArchivedAt\" IS NULL FOR UPDATE")
            .AsNoTracking().ToListAsync(ct);
        if (active.Count == 0) return 404;
        var document = await db.Documents.AsNoTracking().SingleOrDefaultAsync(
            d => d.Id == documentId && d.MatterId == matterId, ct);
        if (document is null) return 404;
        if (await db.SignedRecords.AnyAsync(r => r.DocumentId == documentId, ct) ||
            await db.SignatureRequests.AnyAsync(r => r.DocumentId == documentId && r.RevokedAt == null && r.ExpiresAt > now, ct))
            return 409;

        var signed = pdf.Build(document.Content, signerName, typedSignature, now, document.Sha256, admin: true);
        db.SignedRecords.Add(new SignedRecord
        {
            MatterId = matterId, DocumentId = documentId, AdminUserId = adminUserId,
            SignerName = signerName, TypedSignature = typedSignature, SignedAt = now,
            OriginalSha256 = document.Sha256,
            SignedSha256 = Convert.ToHexString(SHA256.HashData(signed)), Content = signed
        });
        db.MatterActivities.Add(new MatterActivity(matterId, "admin-signed", now, document.Name));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return 201;
    }

    public Task<AdminSignatureDetails?> GetAsync(Guid matterId, Guid documentId, CancellationToken ct) =>
        db.SignedRecords.AsNoTracking().Where(r => r.MatterId == matterId && r.DocumentId == documentId && r.AdminUserId != null &&
            db.Matters.Any(m => m.Id == matterId && m.ArchivedAt == null))
            .Select(r => new AdminSignatureDetails { DocumentId = r.DocumentId, SignerName = r.SignerName, SignedAt = r.SignedAt })
            .SingleOrDefaultAsync(ct);

    public async Task<PdfContent?> DownloadAsync(Guid matterId, Guid documentId, CancellationToken ct)
    {
        var content = await db.SignedRecords.AsNoTracking().Where(r => r.MatterId == matterId && r.DocumentId == documentId &&
            r.AdminUserId != null && db.Matters.Any(m => m.Id == matterId && m.ArchivedAt == null))
            .Select(r => r.Content).SingleOrDefaultAsync(ct);
        return content is null ? null : new PdfContent { Bytes = content, DownloadName = "admin-signed-document.pdf" };
    }
}
