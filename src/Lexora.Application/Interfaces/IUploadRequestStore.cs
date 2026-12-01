using Lexora.Domain.Matters;

namespace Lexora.Application.Interfaces;

public interface IUploadRequestStore
{
    Task<bool> CreateAsync(UploadRequest request, string token, CancellationToken ct);
    Task<List<UploadRequest>?> ListAsync(Guid matterId, int offset, CancellationToken ct);
    Task<bool> RevokeAsync(Guid matterId, Guid id, DateTimeOffset now, CancellationToken ct);
    Task<int> ReviewAsync(Guid matterId, Guid id, DateTimeOffset now, UploadRequest? correction, string? token, CancellationToken ct);
    Task<UploadRequest?> FindAsync(string hash, DateTimeOffset now, CancellationToken ct);
    Task<bool> SubmitAsync(string hash, MatterDocument document, TimeProvider clock, CancellationToken ct);
}
