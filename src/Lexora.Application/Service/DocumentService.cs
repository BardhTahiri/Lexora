using System.Security.Cryptography;
using Lexora.Application.Interfaces;
using Lexora.Domain.ApiResponse;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;
namespace Lexora.Application.Service;

public class DocumentService : IDocumentService
{
    public const int MaxSize = 5 * 1024 * 1024;
    public async Task<ApiResponse> RenameAsync(Guid matterId, Guid id, string? name, CancellationToken ct)
    {
        name = name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length < 5 || name.Length > 160 || name.Any(char.IsControl) || name.Contains('/') || name.Contains('\\') || !name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            return new ErrorResponse("Enter a PDF filename of 5–160 characters without path separators.");
        return await store.RenameAsync(matterId, id, name, ct) ? new SuccessfulResponse(statusCode: 204) : new ErrorResponse("Document not found or matter archived.", 404);
    }
    private readonly IDocumentStore store;
    private readonly IPdfValidator validator;
    private readonly TimeProvider clock;
    public DocumentService(IDocumentStore store, IPdfValidator validator, TimeProvider clock)
    { this.store = store; this.validator = validator; this.clock = clock; }

    public async Task<ApiResponse> UploadAsync(Guid matterId, string name, Stream content, CancellationToken ct, Guid? previousId = null)
    {
        var (document, error) = await ValidatePdfAsync(name, content, validator, clock.GetUtcNow(), ct);
        if (error is not null) return error;
        document!.MatterId = matterId;
        if (!await store.AddAsync(document, ct, previousId)) return new ErrorResponse("Document or matter not found or archived.", 404);
        return new SuccessfulResponse(new DocumentDetails { Id = document.Id, Version = document.Version, Name = document.Name, Size = document.Content.Length, CreatedAt = document.CreatedAt }, 201);
    }

    internal static async Task<(MatterDocument? Document, ErrorResponse? Error)> ValidatePdfAsync(
        string name, Stream content, IPdfValidator validator, DateTimeOffset now, CancellationToken ct)
    {
        name = name.Replace('\\', '/').Split('/').Last().Trim();
        if (name.Length < 5 || name.Length > 160 || name.Any(char.IsControl) || !name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            return (null, new ErrorResponse("Choose a PDF with a filename of up to 160 characters."));
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int count;
        while ((count = await content.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + count > MaxSize) return (null, new ErrorResponse("PDF exceeds 5 MiB.", 413));
            await buffer.WriteAsync(chunk.AsMemory(0, count), ct);
        }
        var bytes = buffer.ToArray();
        if (!validator.IsValid(bytes)) return (null, new ErrorResponse("Choose a valid, unencrypted PDF with 1–200 pages."));
        return (new MatterDocument { Name = name, Content = bytes,
            Sha256 = Convert.ToHexString(SHA256.HashData(bytes)), CreatedAt = now }, null);
    }

    public async Task<ApiResponse> HistoryAsync(Guid matterId, Guid id, int page, CancellationToken ct)
    {
        if (page < 1 || page > 85000000) return new ErrorResponse("Invalid page.");
        var rows = await store.HistoryAsync(matterId, id, (page - 1) * 25, ct);
        if (rows is null) return new ErrorResponse("Document not found.", 404);
        var more = rows.Count > 25;
        if (more) rows.RemoveAt(25);
        return new SuccessfulResponse(new DocumentPage { Items = rows, HasNext = more });
    }

    public async Task<ApiResponse> ListAsync(Guid matterId, int page, string? search, CancellationToken ct)
    {
        search = search?.Trim() ?? "";
        if (search.Length > 160) return new ErrorResponse("Search must be at most 160 characters.");
        if (page < 1 || page > 85000000) return new ErrorResponse("Invalid page.");
        var rows = await store.ListAsync(matterId, (page - 1) * 25, search, ct);
        if (rows is null) return new ErrorResponse("Matter not found or archived.", 404);
        var more = rows.Count > 25;
        if (more) rows.RemoveAt(25);
        return new SuccessfulResponse(new DocumentPage { Items = rows, HasNext = more });
    }

    public async Task<ApiResponse> ReadAsync(Guid matterId, Guid id, bool download, CancellationToken ct)
    {
        var document = await store.ReadAsync(matterId, id, ct);
        if (document is null) return new ErrorResponse("Document not found.", 404);
        return new SuccessfulResponse(new PdfContent { Bytes = document.Content, DownloadName = download ? document.Name : null });
    }
}
