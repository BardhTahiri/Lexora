using Lexora.Domain.Matters;

namespace Lexora.Application.Interfaces;

public interface IMatterStore
{
    Task<Matter?> FindAsync(Guid id, CancellationToken ct);
    Task<bool> SaveAsync(CancellationToken ct);
    Task<bool> ArchiveAsync(Guid id, DateTimeOffset now, CancellationToken ct);
    Task AddAsync(Matter matter, CancellationToken ct);
}
