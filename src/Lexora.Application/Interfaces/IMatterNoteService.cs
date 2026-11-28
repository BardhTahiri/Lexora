using Lexora.Domain.ApiResponse;
using Lexora.Domain.DTOs;

namespace Lexora.Application.Interfaces;

public interface IMatterNoteService
{
    Task<ApiResponse> ListAsync(Guid matterId, int page, CancellationToken ct);
    Task<ApiResponse> CreateAsync(Guid matterId, MatterNoteInput input, string? authorId, string? authorName, CancellationToken ct);
}
