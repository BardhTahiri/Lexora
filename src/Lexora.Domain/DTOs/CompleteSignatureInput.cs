namespace Lexora.Domain.DTOs;

public class CompleteSignatureInput
{
    public string? Token { get; set; }
    public string? SignerName { get; set; }
    public string? TypedSignature { get; set; }
    public bool Consent { get; set; }
}
