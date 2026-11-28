using Lexora.Domain.Matters;

namespace Lexora.Application.Interfaces;

public interface IMatterStore
{
    Task AddAsync(Matter matter, CancellationToken ct);
}
