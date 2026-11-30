namespace Lexora.Domain.Matters;

public class SignedRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? SignatureRequestId { get; set; }
    public Guid? AdminUserId { get; set; }
    public Guid DocumentId { get; set; }
    public Guid MatterId { get; set; }
    public string SignerName { get; set; } = "";
    public string TypedSignature { get; set; } = "";
    public DateTimeOffset SignedAt { get; set; }
    public string OriginalSha256 { get; set; } = "";
    public string SignedSha256 { get; set; } = "";
    public byte[] Content { get; set; } = [];
}
