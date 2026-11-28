using Lexora.Domain.ApiResponse;
using Lexora.Domain.DTOs;

namespace Lexora.Application.Interfaces;

public interface IClientService
{
    Task<List<ClientDetails>> SearchAsync(string? search, int page, CancellationToken ct);
    Task<ApiResponse> CreateAsync(ClientInput input, CancellationToken ct);
    Task<ApiResponse> RenameAsync(Guid id, ClientInput input, CancellationToken ct);
}
