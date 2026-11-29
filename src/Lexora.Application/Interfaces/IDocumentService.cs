using Lexora.Domain.ApiResponse;
namespace Lexora.Application.Interfaces;

public interface IDocumentService
{
    Task<ApiResponse> RenameAsync(Guid matterId, Guid id, string? name, CancellationToken ct);
    Task<ApiResponse> UploadAsync(Guid matterId, string name, Stream content, CancellationToken ct, Guid? previousId = null);
    Task<ApiResponse> HistoryAsync(Guid matterId, Guid id, int page, CancellationToken ct);
    Task<ApiResponse> ListAsync(Guid matterId, int page, string? search, CancellationToken ct);
    Task<ApiResponse> ReadAsync(Guid matterId, Guid id, bool download, CancellationToken ct);
}
