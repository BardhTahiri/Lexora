using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Infrastructure.Persistence;

public class ClientStore : IClientStore
{
    private readonly WorkspaceDb db;

    public ClientStore(WorkspaceDb db)
    {
        this.db = db;
    }

    public Task<List<ClientDetails>> SearchAsync(string search, int offset, int limit, CancellationToken ct)
    {
        var query = db.Clients.AsNoTracking();
        if (search.Length > 0)
        {
            var term = search.ToLowerInvariant();
            query = query.Where(client => client.Name.ToLower().Contains(term));
        }
        return query.OrderBy(client => client.Name).ThenBy(client => client.Id)
            .Skip(offset).Take(limit)
            .Select(client => new ClientDetails { Id = client.Id, Name = client.Name }).ToListAsync(ct);
    }

    public Task<Client?> FindAsync(Guid id, CancellationToken ct) =>
        db.Clients.SingleOrDefaultAsync(client => client.Id == id, ct);

    public async Task AddAsync(Client client, CancellationToken ct)
    {
        db.Clients.Add(client);
        await SaveAsync(ct);
    }

    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
