using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;

namespace Lexora.Application.Interfaces;

public interface IMatterNoteStore
{
    Task<List<MatterNoteDetails>?> ListAsync(Guid matterId, int offset, int limit, CancellationToken ct);
    Task<bool> AddAsync(MatterNote note, CancellationToken ct);
}
