using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;
using Microsoft.EntityFrameworkCore;
using PdfSharp.Pdf.IO;
namespace Lexora.Infrastructure.Persistence;

public class DocumentStore : IDocumentStore
{
    private readonly WorkspaceDb db;
    private readonly TimeProvider clock;
    public DocumentStore(WorkspaceDb db, TimeProvider clock) { this.db = db; this.clock = clock; }
    public async Task<bool> RenameAsync(Guid matterId, Guid id, string name, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var parent = await db.Matters.FromSqlInterpolated($"SELECT * FROM \"Matters\" WHERE \"Id\" = {matterId} AND \"ArchivedAt\" IS NULL FOR UPDATE").AsNoTracking().ToListAsync(ct);
        if (parent.Count == 0) return false;
        var latest = db.Documents.Where(d => d.Id == id && d.MatterId == matterId && !db.Documents.Any(v => v.RootId == d.RootId && v.Version > d.Version));
        var current = await latest.Select(d => d.Name).SingleOrDefaultAsync(ct);
        if (current is null) return false;
        if (current != name)
        {
            await latest.ExecuteUpdateAsync(s => s.SetProperty(d => d.Name, name), ct);
            db.MatterActivities.Add(new MatterActivity(matterId, "document-renamed", clock.GetUtcNow(), name));
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        return true;
    }
    public async Task<bool> AddAsync(MatterDocument document, CancellationToken ct, Guid? previousId = null)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var parent = await db.Matters.FromSqlInterpolated($"SELECT * FROM \"Matters\" WHERE \"Id\" = {document.MatterId} AND \"ArchivedAt\" IS NULL FOR UPDATE").AsNoTracking().ToListAsync(ct);
        if (parent.Count == 0) return false;
        document.RootId = document.Id;
        if (previousId.HasValue)
        {
            var previous = await db.Documents.AsNoTracking().SingleOrDefaultAsync(d => d.Id == previousId && d.MatterId == document.MatterId, ct);
            if (previous is null) return false;
            document.RootId = previous.RootId;
            document.Version = await db.Documents.Where(d => d.RootId == previous.RootId).MaxAsync(d => d.Version, ct) + 1;
        }
        db.Documents.Add(document);
        db.MatterActivities.Add(new MatterActivity(document.MatterId,
            previousId.HasValue ? "document-version-added" : "document-uploaded", document.CreatedAt, document.Name));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }
    public async Task<List<DocumentDetails>?> ListAsync(Guid matterId, int offset, string search, CancellationToken ct)
    {
        if (!await db.Matters.AnyAsync(m => m.Id == matterId && m.ArchivedAt == null, ct)) return null;
        // Escape LIKE metacharacters so filenames are searched literally.
        var pattern = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
        return await db.Documents.Where(d => d.MatterId == matterId && !db.Documents.Any(v => v.RootId == d.RootId && v.Version > d.Version) && EF.Functions.ILike(d.Name, pattern, "\\")).OrderByDescending(d => d.CreatedAt).ThenBy(d => d.Id)
            .Skip(offset).Take(26).Select(d => new DocumentDetails { Id = d.Id, Version = d.Version, Name = d.Name, Size = d.Content.Length, CreatedAt = d.CreatedAt }).ToListAsync(ct);
    }
    public async Task<List<DocumentDetails>?> HistoryAsync(Guid matterId, Guid id, int offset, CancellationToken ct)
    {
        var root = await db.Documents.Where(d => d.Id == id && d.MatterId == matterId && db.Matters.Any(m => m.Id == matterId && m.ArchivedAt == null)).Select(d => (Guid?)d.RootId).SingleOrDefaultAsync(ct);
        if (root is null) return null;
        return await db.Documents.Where(d => d.RootId == root && d.MatterId == matterId).OrderByDescending(d => d.Version).Skip(offset).Take(26)
            .Select(d => new DocumentDetails { Id = d.Id, Version = d.Version, Name = d.Name, Size = d.Content.Length, CreatedAt = d.CreatedAt }).ToListAsync(ct);
    }
    public Task<MatterDocument?> ReadAsync(Guid matterId, Guid id, CancellationToken ct) =>
        db.Documents.AsNoTracking().SingleOrDefaultAsync(d => d.Id == id && d.MatterId == matterId && db.Matters.Any(m => m.Id == matterId && m.ArchivedAt == null), ct);
}

public class PdfValidator : IPdfValidator
{
    public bool IsValid(byte[] content)
    {
        if (content.Length < 8 || !content.AsSpan(0, 5).SequenceEqual("%PDF-"u8)) return false;
        try
        {
            using var stream = new MemoryStream(content, false);
            using var pdf = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
            return !pdf.SecuritySettings.IsEncrypted && pdf.PageCount is > 0 and <= 200;
        }
        catch (Exception e) when (e is not OutOfMemoryException) { return false; }
    }
}
