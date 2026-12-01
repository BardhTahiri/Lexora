using System.Security.Cryptography;
using System.ComponentModel.DataAnnotations;
using Lexora.Application.Interfaces;
using Lexora.Domain.ApiResponse;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;

namespace Lexora.Application.Service;

public class UploadRequestService(IUploadRequestStore store, IPdfValidator validator, TimeProvider clock, bool emailEnabled)
{
    public async Task<ApiResponse> CreateAsync(Guid matterId, string? label, string? email, CancellationToken ct)
    {
        label = label?.Trim();
        if (string.IsNullOrEmpty(label) || label.Length > 160 || label.Any(char.IsControl))
            return new ErrorResponse("Enter a document request of up to 160 characters.");
        email = email?.Trim();
        if (EmailError(email) is { } error) return error;
        var bytes = RandomNumberGenerator.GetBytes(32);
        var token = Convert.ToHexString(bytes);
        var now = clock.GetUtcNow();
        var request = new UploadRequest { MatterId = matterId, Label = label, TokenHash = Hash(bytes),
            CreatedAt = now, ExpiresAt = now.AddDays(7), RecipientEmail = string.IsNullOrEmpty(email) ? null : email };
        return await store.CreateAsync(request, token, ct)
            ? new SuccessfulResponse(new CreatedUploadRequest { Token = token }, 201)
            : new ErrorResponse("Matter unavailable.", 404);
    }

    public async Task<ApiResponse> ListAsync(Guid matterId, int page, CancellationToken ct)
    {
        if (page < 1 || page > 85000000) return new ErrorResponse("Invalid page.");
        var rows = await store.ListAsync(matterId, (page - 1) * 25, ct);
        if (rows is null) return new ErrorResponse("Matter unavailable.", 404);
        var now = clock.GetUtcNow();
        return new SuccessfulResponse(new UploadRequestPage { EmailEnabled = emailEnabled, HasNext = rows.Count > 25, Items = rows.Take(25).Select(r => new UploadRequestDetails
        {
            Id = r.Id, Label = r.Label, ExpiresAt = r.ExpiresAt, DocumentId = r.DocumentId,
            ReviewedAt = r.ReviewedAt, CorrectsRequestId = r.CorrectsRequestId, CorrectionInstructions = r.CorrectionInstructions,
            RecipientEmail = r.RecipientEmail, EmailSentAt = r.EmailSentAt, ReminderSentAt = r.ReminderSentAt,
            EmailFailedAt = r.EmailFailedAt, EmailPending = r.NextEmailAt.HasValue && r.ExpiresAt > now && r.RevokedAt == null && r.DocumentId == null,
            Status = r.ReviewedAt != null ? (r.CorrectionRequested ? "Correction requested" : "Accepted")
                : r.DocumentId != null ? "Submitted" : r.RevokedAt != null ? "Revoked" : r.ExpiresAt <= now ? "Expired" : "Awaiting upload"
        }).ToList() });
    }

    public async Task<ApiResponse> RevokeAsync(Guid matterId, Guid id, CancellationToken ct) =>
        await store.RevokeAsync(matterId, id, clock.GetUtcNow(), ct)
            ? new SuccessfulResponse(statusCode: 204) : new ErrorResponse("Request unavailable.", 404);

    public async Task<ApiResponse> InspectAsync(string? token, CancellationToken ct)
    {
        var hash = TokenHash(token);
        var request = hash is null ? null : await store.FindAsync(hash, clock.GetUtcNow(), ct);
        return request is null ? Unavailable() : new SuccessfulResponse(new UploadRequestPreview
            { Label = request.Label, CorrectionInstructions = request.CorrectionInstructions });
    }

    public async Task<ApiResponse> ReviewAsync(Guid matterId, Guid id, UploadReviewInput input, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        UploadRequest? correction = null;
        byte[]? token = null;
        if (input.Decision == "correct")
        {
            var email = input.Email?.Trim();
            if (EmailError(email) is { } error) return error;
            var instructions = input.Instructions?.Trim();
            if (string.IsNullOrEmpty(instructions) || instructions.Length > 1000 ||
                instructions.Any(c => char.IsControl(c) && c is not ('\r' or '\n' or '\t')))
                return new ErrorResponse("Enter correction instructions of up to 1000 characters.");
            token = RandomNumberGenerator.GetBytes(32);
            correction = new UploadRequest { MatterId = matterId, CorrectsRequestId = id,
                CorrectionInstructions = instructions, TokenHash = Hash(token), CreatedAt = now, ExpiresAt = now.AddDays(7),
                RecipientEmail = string.IsNullOrEmpty(email) ? null : email };
        }
        else if (input.Decision != "accept" || !string.IsNullOrWhiteSpace(input.Instructions) || !string.IsNullOrWhiteSpace(input.Email))
            return new ErrorResponse("Choose accept or correct.");

        var rawToken = token is null ? null : Convert.ToHexString(token);
        var status = await store.ReviewAsync(matterId, id, now, correction, rawToken, ct);
        return status switch
        {
            204 => new SuccessfulResponse(statusCode: 204),
            201 => new SuccessfulResponse(new CreatedUploadRequest { Token = rawToken! }, 201),
            409 => new ErrorResponse("The request has no submission or has already been reviewed.", 409),
            _ => new ErrorResponse("Request unavailable.", 404)
        };
    }

    public async Task<ApiResponse> SubmitAsync(string? token, string name, Stream content, CancellationToken ct)
    {
        var hash = TokenHash(token);
        if (hash is null || await store.FindAsync(hash, clock.GetUtcNow(), ct) is null) return Unavailable();
        var (document, error) = await DocumentService.ValidatePdfAsync(name, content, validator, clock.GetUtcNow(), ct);
        if (error is not null) return error;
        return await store.SubmitAsync(hash, document!, clock, ct)
            ? new SuccessfulResponse(statusCode: 204) : Unavailable();
    }

    private static ErrorResponse Unavailable() => new("Upload link unavailable.", 404);
    private ErrorResponse? EmailError(string? email)
    {
        if (string.IsNullOrEmpty(email)) return null;
        if (!emailEnabled) return new ErrorResponse("Email delivery is disabled. Share the link manually.", 409);
        if (email.Length > 254 || email.Any(char.IsControl) || !new EmailAddressAttribute().IsValid(email))
            return new ErrorResponse("Enter a valid recipient email address.");
        return null;
    }
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private static string? TokenHash(string? token) => token is { Length: 64 } && token.All(Uri.IsHexDigit)
        ? Hash(Convert.FromHexString(token)) : null;
}
