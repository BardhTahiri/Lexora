using System.Security.Cryptography;
using Lexora.Application.Interfaces;
using Lexora.Domain.ApiResponse;
using Lexora.Domain.DTOs;
namespace Lexora.Application.Service;

public class PublicSignatureService : IPublicSignatureService
{
    private readonly IPublicSignatureStore store;
    private readonly TimeProvider clock;
    public PublicSignatureService(IPublicSignatureStore store, TimeProvider clock) { this.store = store; this.clock = clock; }
    public Task<ApiResponse> InspectAsync(string? token, CancellationToken ct) => ReadAsync(token, false, ct);
    public Task<ApiResponse> DownloadAsync(string? token, CancellationToken ct) => ReadAsync(token, true, ct);
    public async Task<ApiResponse> StartAsync(string? token, CancellationToken ct)
    {
        var hash = TokenHash(token);
        if (hash is null) return new ErrorResponse("Link unavailable.", 404);
        return await store.StartAsync(hash, clock.GetUtcNow(), ct) == 204
            ? new SuccessfulResponse(statusCode: 204) : new ErrorResponse("Link unavailable.", 404);
    }

    public async Task<ApiResponse> CompleteAsync(CompleteSignatureInput input, CancellationToken ct)
    {
        var hash = TokenHash(input.Token);
        if (hash is null) return new ErrorResponse("Link unavailable.", 404);
        var name = input.SignerName?.Trim() ?? "";
        var signature = input.TypedSignature?.Trim() ?? "";
        if (!input.Consent || name.Length is < 1 or > 120 || signature.Length is < 1 or > 120 ||
            name.Any(char.IsControl) || signature.Any(char.IsControl) ||
            !string.Equals(name, signature, StringComparison.OrdinalIgnoreCase))
            return new ErrorResponse("Confirm consent, your name, and a typed signature.");
        var status = await store.CompleteAsync(hash, name, signature, clock.GetUtcNow(), ct);
        return status == 204 ? new SuccessfulResponse(statusCode: 204) :
            new ErrorResponse(status == 409 ? "This document version has already been signed." : "Link unavailable.", status);
    }

    private static string? TokenHash(string? token) => token is { Length: 64 } && token.All(Uri.IsHexDigit)
        ? Convert.ToHexString(SHA256.HashData(Convert.FromHexString(token))) : null;

    private async Task<ApiResponse> ReadAsync(string? token, bool download, CancellationToken ct)
    {
        if (token is null || token.Length != 64 || !token.All(Uri.IsHexDigit))
            return new ErrorResponse("Link unavailable.", 404);
        var bytes = Convert.FromHexString(token);
        var hash = Convert.ToHexString(SHA256.HashData(bytes));
        var found = download
            ? await DownloadResultAsync(hash, ct)
            : await store.FindAsync(hash, clock.GetUtcNow(), false, ct);
        if (found is null || found.Value.Request.TokenHash is null ||
            !CryptographicOperations.FixedTimeEquals(Convert.FromHexString(found.Value.Request.TokenHash), Convert.FromHexString(hash)) ||
            found.Value.Request.RevokedAt.HasValue || found.Value.Request.ExpiresAt <= clock.GetUtcNow())
            return new ErrorResponse("Link unavailable.", 404);
        if (download)
            return new SuccessfulResponse(new PdfContent { Bytes = found.Value.Content!, DownloadName = found.Value.DocumentName });

        return new SuccessfulResponse(new SignaturePreview { SignerName = found.Value.Request.SignerName,
            DocumentName = found.Value.DocumentName, Version = found.Value.Version, ExpiresAt = found.Value.Request.ExpiresAt,
            SignedAt = found.Value.Request.SignedAt });
    }

    private async Task<(Lexora.Domain.Matters.SignatureRequest Request, string DocumentName, int Version, byte[]? Content)?> DownloadResultAsync(
        string hash, CancellationToken ct)
    {
        var result = await store.DownloadAsync(hash, clock.GetUtcNow(), ct);
        return result is null ? null : (result.Value.Request, result.Value.DocumentName, result.Value.Version, result.Value.Content);
    }
}
