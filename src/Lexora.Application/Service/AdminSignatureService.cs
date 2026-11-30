using Lexora.Application.Interfaces;
using Lexora.Domain.ApiResponse;
using Lexora.Domain.DTOs;

namespace Lexora.Application.Service;

public class AdminSignatureService : IAdminSignatureService
{
    private readonly IAdminSignatureStore store;
    private readonly TimeProvider clock;

    public AdminSignatureService(IAdminSignatureStore store, TimeProvider clock)
    { this.store = store; this.clock = clock; }

    public async Task<ApiResponse> SignAsync(Guid matterId, Guid documentId, AdminSignatureInput input,
        string? userId, string? displayName, CancellationToken ct)
    {
        if (!Guid.TryParse(userId, out var adminId) || adminId == Guid.Empty || string.IsNullOrWhiteSpace(displayName))
            return new ErrorResponse("Please sign in again.", 401);
        var name = displayName.Trim();
        var signature = input.TypedSignature?.Trim() ?? "";
        if (!input.Consent || name.Length > 120 || name.Any(char.IsControl) ||
            signature.Length is < 1 or > 120 || signature.Any(char.IsControl) ||
            !string.Equals(name, signature, StringComparison.OrdinalIgnoreCase))
            return new ErrorResponse("Confirm consent and type your account name as the signature.");

        var now = clock.GetUtcNow();
        var result = await store.SignAsync(matterId, documentId, adminId, name, signature, now, ct);
        return result == 201
            ? new SuccessfulResponse(new AdminSignatureDetails { DocumentId = documentId, SignerName = name, SignedAt = now }, 201)
            : new ErrorResponse(result == 409 ? "This PDF version is already signed or has an active client invitation." : "Document not found or matter archived.", result);
    }

    public async Task<ApiResponse> GetAsync(Guid matterId, Guid documentId, CancellationToken ct)
    {
        var record = await store.GetAsync(matterId, documentId, ct);
        return record is null ? new ErrorResponse("Admin signature not found.", 404) : new SuccessfulResponse(record);
    }

    public async Task<ApiResponse> DownloadAsync(Guid matterId, Guid documentId, CancellationToken ct)
    {
        var pdf = await store.DownloadAsync(matterId, documentId, ct);
        return pdf is null ? new ErrorResponse("Admin-signed PDF not found.", 404) : new SuccessfulResponse(pdf);
    }
}
