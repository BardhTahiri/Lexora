namespace Lexora.Domain.DTOs;

public class CreateSignatureRequestInput
{
    public string? SignerName { get; set; }
    public string? Email { get; set; }
}

public class SignatureRequestDetails
{
    public Guid Id { get; set; }
    public Guid DocumentId { get; set; }
    public string SignerName { get; set; } = "";
    public string Email { get; set; } = "";
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public DateTimeOffset? ViewedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? SignedAt { get; set; }
    public string Status { get; set; } = "";
}
