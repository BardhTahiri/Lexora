using Lexora.Domain.DTOs;

namespace Lexora.Application.Interfaces;

public interface IClientService
{
    Task<List<ClientDetails>> SearchAsync(string? search, int page, CancellationToken ct);
    Task<ClientDetails> CreateAsync(ClientInput input, CancellationToken ct);
    Task<bool> RenameAsync(Guid id, ClientInput input, CancellationToken ct);
}
