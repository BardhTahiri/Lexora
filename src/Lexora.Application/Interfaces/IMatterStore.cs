using Lexora.Domain.Matters;
using Lexora.Domain.DTOs;

namespace Lexora.Application.Interfaces;

public interface IMatterStore
{
    Task<List<MatterSummary>> SearchAsync(MatterSearch query, int offset, int limit, CancellationToken ct);
    Task<MatterSummary?> GetSummaryAsync(Guid id, CancellationToken ct);
    Task<Matter?> FindAsync(Guid id, CancellationToken ct);
    Task<bool> SaveAsync(CancellationToken ct);
    Task<bool> ArchiveAsync(Guid id, DateTimeOffset now, CancellationToken ct);
    Task AddAsync(Matter matter, CancellationToken ct);
}
