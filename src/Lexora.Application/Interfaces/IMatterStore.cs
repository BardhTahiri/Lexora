using Lexora.Domain.Matters;

namespace Lexora.Application.Interfaces;

public interface IMatterStore
{
    Task<Matter?> FindAsync(Guid id, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
    Task AddAsync(Matter matter, CancellationToken ct);
}
