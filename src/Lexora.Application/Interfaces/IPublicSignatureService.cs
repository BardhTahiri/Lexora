using Lexora.Domain.ApiResponse;
using Lexora.Domain.Matters;
namespace Lexora.Application.Interfaces;

public interface IPublicSignatureService
{
    Task<ApiResponse> InspectAsync(string? token, CancellationToken ct);
    Task<ApiResponse> DownloadAsync(string? token, CancellationToken ct);
    Task<ApiResponse> StartAsync(string? token, CancellationToken ct);
    Task<ApiResponse> CompleteAsync(Lexora.Domain.DTOs.CompleteSignatureInput input, CancellationToken ct);
}

public interface IPublicSignatureStore
{
    Task<(SignatureRequest Request, string DocumentName, int Version, byte[]? Content)?> FindAsync(
        string hash, DateTimeOffset now, bool includeContent, CancellationToken ct);
    Task<(SignatureRequest Request, string DocumentName, int Version, byte[] Content)?> DownloadAsync(
        string hash, DateTimeOffset now, CancellationToken ct);
    Task<int> StartAsync(string hash, DateTimeOffset now, CancellationToken ct);
    Task<int> CompleteAsync(string hash, string signerName, string typedSignature, DateTimeOffset now, CancellationToken ct);
}

public interface ISignedPdfBuilder
{
    byte[] Build(byte[] original, string signerName, string typedSignature, DateTimeOffset signedAt, string originalHash, bool admin = false);
}
