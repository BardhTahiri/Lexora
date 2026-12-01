namespace Lexora.Domain.Matters;

public class UploadRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MatterId { get; set; }
    public string Label { get; set; } = "";
    public string TokenHash { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public Guid? DocumentId { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public bool CorrectionRequested { get; set; }
    public Guid? CorrectsRequestId { get; set; }
    public string? CorrectionInstructions { get; set; }
    public string? RecipientEmail { get; set; }
    public string? EncryptedEmailToken { get; set; }
    public DateTimeOffset? NextEmailAt { get; set; }
    public DateTimeOffset? EmailSentAt { get; set; }
    public DateTimeOffset? ReminderSentAt { get; set; }
    public DateTimeOffset? EmailFailedAt { get; set; }
    public int EmailAttempts { get; set; }
}
