using Lexora.Domain.ApiResponse;
using Lexora.Domain.DTOs;

namespace Lexora.Application.Interfaces;

public interface IMatterTaskService
{
    Task<ApiResponse> ListAsync(Guid matterId, int page, CancellationToken ct);
    Task<ApiResponse> CreateAsync(Guid matterId, MatterTaskInput input, CancellationToken ct);
    Task<ApiResponse> SetCompletedAsync(Guid matterId, Guid id, TaskCompletionInput input, CancellationToken ct);
}
