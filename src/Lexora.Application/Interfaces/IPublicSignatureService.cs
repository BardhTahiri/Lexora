using Lexora.Domain.ApiResponse;
using Lexora.Domain.Matters;
namespace Lexora.Application.Interfaces;

public interface IPublicSignatureService
{
    Task<ApiResponse> InspectAsync(string? token, CancellationToken ct);
}

public interface IPublicSignatureStore
{
    Task<(SignatureRequest Request, string DocumentName, int Version)?> FindAsync(string hash, CancellationToken ct);
}
