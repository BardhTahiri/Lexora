using Lexora.Domain.DTOs;

namespace Lexora.Application.Interfaces;

public interface IAdminSignatureStore
{
    Task<int> SignAsync(Guid matterId, Guid documentId, Guid adminUserId, string signerName, string typedSignature, DateTimeOffset now, CancellationToken ct);
    Task<AdminSignatureDetails?> GetAsync(Guid matterId, Guid documentId, CancellationToken ct);
    Task<PdfContent?> DownloadAsync(Guid matterId, Guid documentId, CancellationToken ct);
}
