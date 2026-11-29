using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;
namespace Lexora.Application.Interfaces;

public interface IDocumentStore
{
    Task<bool> RenameAsync(Guid matterId, Guid id, string name, CancellationToken ct);
    Task<bool> AddAsync(MatterDocument document, CancellationToken ct);
    Task<List<DocumentDetails>?> ListAsync(Guid matterId, int offset, string search, CancellationToken ct);
    Task<MatterDocument?> ReadAsync(Guid matterId, Guid id, CancellationToken ct);
}

public interface IPdfValidator
{
    bool IsValid(byte[] content);
}
