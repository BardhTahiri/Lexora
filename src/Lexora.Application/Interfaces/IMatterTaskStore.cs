using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;

namespace Lexora.Application.Interfaces;

public interface IMatterTaskStore
{
    Task<List<MatterTaskDetails>?> ListAsync(Guid matterId, int offset, int limit, CancellationToken ct);
    Task<bool> AddAsync(MatterTask task, CancellationToken ct);
    Task<bool> SetCompletedAsync(Guid matterId, Guid id, bool completed, DateTimeOffset now, CancellationToken ct);
}
