using Lexora.Domain.ApiResponse;
using Lexora.Domain.DTOs;
namespace Lexora.Application.Interfaces;

public interface ISignatureRequestService
{
    Task<ApiResponse> CreateAsync(Guid matterId, Guid documentId, CreateSignatureRequestInput input, CancellationToken ct);
    Task<ApiResponse> ListAsync(Guid matterId, Guid documentId, CancellationToken ct);
    Task<ApiResponse> RevokeAsync(Guid matterId, Guid documentId, Guid id, CancellationToken ct);
    Task<ApiResponse> SignedAsync(Guid matterId, Guid documentId, Guid id, CancellationToken ct);
}
