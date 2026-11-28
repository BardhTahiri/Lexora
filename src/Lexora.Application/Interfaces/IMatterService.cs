using Lexora.Domain.ApiResponse;
using Lexora.Domain.DTOs;

namespace Lexora.Application.Interfaces;

public interface IMatterService
{
    Task<MatterPage> SearchAsync(MatterSearch query, CancellationToken ct);
    Task<bool> ArchiveAsync(Guid id, CancellationToken ct);
    Task<bool> EditAsync(Guid id, EditMatterInput input, CancellationToken ct);
    Task<Guid?> OpenAsync(Guid clientId, OpenMatterInput input, CancellationToken ct);
}
