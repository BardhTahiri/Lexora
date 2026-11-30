using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using Lexora.Application.Interfaces;
using Lexora.Domain.ApiResponse;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;
namespace Lexora.Application.Service;

public class SignatureRequestService : ISignatureRequestService
{
    private readonly ISignatureRequestStore store;
    private readonly TimeProvider clock;
    public SignatureRequestService(ISignatureRequestStore store, TimeProvider clock) { this.store = store; this.clock = clock; }
    public async Task<ApiResponse> CreateAsync(Guid matterId, Guid documentId, CreateSignatureRequestInput input, CancellationToken ct)
    {
        var name = input.SignerName?.Trim() ?? "";
        var email = input.Email?.Trim() ?? "";
        if (name.Length is < 1 or > 120 || name.Any(char.IsControl) || email.Length > 254 || email.Any(char.IsControl) || !new EmailAddressAttribute().IsValid(email))
            return new ErrorResponse("Enter a signer name up to 120 characters and a valid email address.");
        var now = clock.GetUtcNow();
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var request = new SignatureRequest { MatterId = matterId, DocumentId = documentId, SignerName = name, Email = email, CreatedAt = now, ExpiresAt = now.AddDays(7), TokenHash = Convert.ToHexString(SHA256.HashData(Convert.FromHexString(token))) };
        var status = await store.CreateAsync(request, token, ct);
        return status == 201 ? new SuccessfulResponse(Details(request, now), 201) : new ErrorResponse(status == 409 ? "This version already has an active request." : "Document not found or matter archived.", status);
    }
    public async Task<ApiResponse> ListAsync(Guid matterId, Guid documentId, CancellationToken ct)
    {
        var rows = await store.ListAsync(matterId, documentId, ct);
        return rows is null ? new ErrorResponse("Document not found.", 404) : new SuccessfulResponse(rows.Select(r => Details(r, clock.GetUtcNow())).ToList());
    }
    public async Task<ApiResponse> RevokeAsync(Guid matterId, Guid documentId, Guid id, CancellationToken ct) =>
        await store.RevokeAsync(matterId, documentId, id, clock.GetUtcNow(), ct) ? new SuccessfulResponse(statusCode: 204) : new ErrorResponse("Request not found or matter archived.", 404);
    public async Task<ApiResponse> SignedAsync(Guid matterId, Guid documentId, Guid id, CancellationToken ct)
    {
        var record = await store.SignedAsync(matterId, documentId, id, ct);
        return record is null ? new ErrorResponse("Signed PDF not found.", 404) :
            new SuccessfulResponse(new PdfContent { Bytes = record.Content, DownloadName = "signed-document.pdf" });
    }
    private static SignatureRequestDetails Details(SignatureRequest r, DateTimeOffset now) => new()
    {
        Id = r.Id, DocumentId = r.DocumentId, SignerName = r.SignerName, Email = r.Email, ExpiresAt = r.ExpiresAt,
        SentAt = r.SentAt, ViewedAt = r.ViewedAt, StartedAt = r.StartedAt, SignedAt = r.SignedAt,
        Status = r.SignedAt.HasValue ? "Signed" : r.RevokedAt.HasValue ? "Revoked"
            : r.ExpiresAt <= now ? "Expired" : r.StartedAt.HasValue ? "Started"
            : r.ViewedAt.HasValue ? "Viewed" : r.SentAt.HasValue ? "Sent"
            : r.DeliveryFailedAt.HasValue ? "Delivery failed" : "Prepared"
    };
}
