namespace Lexora.Domain.DTOs;

public class AdminSignatureInput
{
    public string? TypedSignature { get; set; }
    public bool Consent { get; set; }
}

public class AdminSignatureDetails
{
    public Guid DocumentId { get; set; }
    public string SignerName { get; set; } = "";
    public DateTimeOffset SignedAt { get; set; }
}
