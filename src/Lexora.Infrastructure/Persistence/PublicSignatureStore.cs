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
}
