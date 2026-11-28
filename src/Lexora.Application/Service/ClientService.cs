using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;

namespace Lexora.Application.Service;

public class ClientService : IClientService
{
    private readonly IClientStore store;

    public ClientService(IClientStore store)
    {
        this.store = store;
    }

    public Task<List<ClientDetails>> SearchAsync(string? search, int page, CancellationToken ct)
    {
        const int pageSize = 25;
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        return store.SearchAsync(search?.Trim() ?? "", checked((page - 1) * pageSize), pageSize, ct);
    }

    public async Task<ClientDetails> CreateAsync(ClientInput input, CancellationToken ct)
    {
        var client = new Client(input.Name);
        await store.AddAsync(client, ct);
        return new ClientDetails { Id = client.Id, Name = client.Name };
    }

    public async Task<bool> RenameAsync(Guid id, ClientInput input, CancellationToken ct)
    {
        var client = await store.FindAsync(id, ct);
        if (client is null) return false;
        client.Rename(input.Name);
        await store.SaveAsync(ct);
        return true;
    }
}
