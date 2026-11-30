using Lexora.Domain.ApiResponse;
using Lexora.Domain.DTOs;

namespace Lexora.Application.Interfaces;

public interface IAdminSignatureService
{
    Task<ApiResponse> SignAsync(Guid matterId, Guid documentId, AdminSignatureInput input, string? userId, string? displayName, CancellationToken ct);
    Task<ApiResponse> GetAsync(Guid matterId, Guid documentId, CancellationToken ct);
    Task<ApiResponse> DownloadAsync(Guid matterId, Guid documentId, CancellationToken ct);
}
