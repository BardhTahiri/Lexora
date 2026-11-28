using Lexora.Domain.DTOs;

namespace Lexora.Application.Interfaces;

public interface IMatterService
{
    Task<bool> EditAsync(Guid id, EditMatterInput input, CancellationToken ct);
    Task<Guid?> OpenAsync(Guid clientId, OpenMatterInput input, CancellationToken ct);
}
