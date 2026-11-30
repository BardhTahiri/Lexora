using Lexora.Domain.ApiResponse;
using Lexora.Domain.DTOs;

namespace Lexora.Application.Interfaces;

public interface IMatterService
{
    Task<MatterPage> SearchAsync(MatterSearch query, CancellationToken ct);
    Task<ApiResponse> GetAsync(Guid id, CancellationToken ct);
    Task<ApiResponse> ArchiveAsync(Guid id, CancellationToken ct);
    Task<ApiResponse> EditAsync(Guid id, EditMatterInput input, CancellationToken ct);
    Task<ApiResponse> OpenAsync(Guid clientId, OpenMatterInput input, CancellationToken ct);
}
