namespace Lexora.Domain.DTOs;

public class InspectSignatureInput
{
    public string? Token { get; set; }
}

public class SignaturePreview
{
    public string SignerName { get; set; } = "";
    public string DocumentName { get; set; } = "";
    public int Version { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? SignedAt { get; set; }
}
