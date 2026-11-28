using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;

namespace Lexora.Application.Interfaces;

public interface IClientStore
{
    Task<List<ClientDetails>> SearchAsync(string search, int offset, int limit, CancellationToken ct);
    Task<Client?> FindAsync(Guid id, CancellationToken ct);
    Task AddAsync(Client client, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
}
