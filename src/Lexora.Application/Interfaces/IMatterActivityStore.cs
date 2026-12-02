using Lexora.Domain.DTOs;

namespace Lexora.Application.Interfaces;

public interface IMatterActivityStore
{
    Task<MatterActivityPage?> ListAsync(Guid matterId, int offset, CancellationToken ct);
}
