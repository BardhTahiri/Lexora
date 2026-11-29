using Lexora.Application.Interfaces;
using Lexora.Application.Service;
using Lexora.Domain.ApiResponse;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;
using Lexora.Infrastructure.Persistence;
using PdfSharp.Pdf;
using Xunit;

namespace Lexora.Tests;

public class DocumentTests
{
    public static byte[] Pdf(int pages = 1, bool encrypted = false)
    {
        using var pdf = new PdfDocument();
        for (var i = 0; i < pages; i++) pdf.AddPage();
        if (encrypted) pdf.SecuritySettings.UserPassword = "Fictional-test-only";
        using var stream = new MemoryStream();
        pdf.Save(stream, false);
        return stream.ToArray();
    }

    [Fact]
    public void Parser_checks_content_encryption_and_page_limit()
    {
        var validator = new PdfValidator();
        Assert.True(validator.IsValid(Pdf()));
        Assert.True(validator.IsValid(Pdf(200)));
        Assert.False(validator.IsValid(Pdf(201)));
        Assert.False(validator.IsValid(Pdf(encrypted: true)));
        Assert.False(validator.IsValid([]));
        Assert.False(validator.IsValid("%PDF-1.7\nfake content"u8.ToArray()));
        Assert.False(validator.IsValid("<html>not a PDF</html>"u8.ToArray()));
    }

    [Theory]
    [InlineData("file.exe", 100, 400)]
    [InlineData("file.pdf", 5242881, 413)]
    [InlineData("file.pdf", 0, 400)]
    public async Task Invalid_upload_never_reaches_storage(string name, int size, int status)
    {
        var store = new CapturingStore();
        var service = new DocumentService(store, new PdfValidator(), TimeProvider.System);
        using var stream = new MemoryStream(new byte[size]);
        var response = await service.UploadAsync(Guid.NewGuid(), name, stream, default);
        Assert.Equal(status, Assert.IsType<ErrorResponse>(response).StatusCode);
        Assert.Null(store.Document);
    }

    [Fact]
    public async Task Service_preserves_bytes_hash_and_normalizes_filename()
    {
        var store = new CapturingStore();
        var bytes = Pdf();
        var service = new DocumentService(store, new PdfValidator(), TimeProvider.System);
        using var stream = new MemoryStream(bytes);
        var response = await service.UploadAsync(Guid.NewGuid(), "C:\\fakepath\\brief.pdf", stream, default);
        Assert.Equal(201, response.StatusCode);
        Assert.Equal("brief.pdf", store.Document!.Name);
        Assert.Equal(bytes, store.Document.Content);
        Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)), store.Document.Sha256);
    }

    private class CapturingStore : IDocumentStore
    {
        public Task<bool> RenameAsync(Guid matterId, Guid id, string name, CancellationToken ct) => throw new NotImplementedException();
        public MatterDocument? Document { get; private set; }
        public Task<List<DocumentDetails>?> HistoryAsync(Guid matterId, Guid id, int offset, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> AddAsync(MatterDocument document, CancellationToken ct, Guid? previousId = null)
        { Document = document; return Task.FromResult(true); }
        public Task<List<DocumentDetails>?> ListAsync(Guid matterId, int offset, string search, CancellationToken ct) => throw new NotImplementedException();
        public Task<MatterDocument?> ReadAsync(Guid matterId, Guid id, CancellationToken ct) => throw new NotImplementedException();
    }
}
