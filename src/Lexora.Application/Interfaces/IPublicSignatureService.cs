using Lexora.Domain.ApiResponse;
using Lexora.Domain.Matters;
namespace Lexora.Application.Interfaces;

public interface IPublicSignatureService
{
    Task<ApiResponse> InspectAsync(string? token, CancellationToken ct);
    Task<ApiResponse> DownloadAsync(string? token, CancellationToken ct);
}

public interface IPublicSignatureStore
{
    Task<(SignatureRequest Request, string DocumentName, int Version, byte[]? Content)?> FindAsync(
        string hash, DateTimeOffset now, bool includeContent, CancellationToken ct);
    Task<(SignatureRequest Request, string DocumentName, int Version, byte[] Content)?> DownloadAsync(
        string hash, DateTimeOffset now, CancellationToken ct);
}
