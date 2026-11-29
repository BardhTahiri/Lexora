using Lexora.Domain.Matters;
namespace Lexora.Application.Interfaces;

public interface ISignatureRequestStore
{
    Task<int> CreateAsync(SignatureRequest request, string token, CancellationToken ct);
    Task<List<SignatureRequest>?> ListAsync(Guid matterId, Guid documentId, CancellationToken ct);
    Task<bool> RevokeAsync(Guid matterId, Guid documentId, Guid id, DateTimeOffset now, CancellationToken ct);
}
