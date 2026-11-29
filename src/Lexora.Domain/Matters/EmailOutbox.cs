namespace Lexora.Domain.Matters;

public class EmailOutbox
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SignatureRequestId { get; set; }
    public string EncryptedToken { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
}
