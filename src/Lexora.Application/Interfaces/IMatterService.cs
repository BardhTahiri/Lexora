using Lexora.Domain.DTOs;

namespace Lexora.Application.Interfaces;

public interface IMatterService
{
    Task<Guid?> OpenAsync(Guid clientId, OpenMatterInput input, CancellationToken ct);
}
