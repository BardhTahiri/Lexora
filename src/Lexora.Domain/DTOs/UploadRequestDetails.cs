namespace Lexora.Domain.DTOs;

public class UploadRequestInput
{
    public string? Label { get; set; }
    public string? Email { get; set; }
}

public class UploadRequestDetails
{
    public Guid Id { get; set; }
    public string Label { get; set; } = "";
    public DateTimeOffset ExpiresAt { get; set; }
    public string Status { get; set; } = "";
    public Guid? DocumentId { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public Guid? CorrectsRequestId { get; set; }
    public string? CorrectionInstructions { get; set; }
    public string? RecipientEmail { get; set; }
    public DateTimeOffset? EmailSentAt { get; set; }
    public DateTimeOffset? ReminderSentAt { get; set; }
    public DateTimeOffset? EmailFailedAt { get; set; }
    public bool EmailPending { get; set; }
}

public class UploadReviewInput
{
    public string? Decision { get; set; }
    public string? Instructions { get; set; }
    public string? Email { get; set; }
}

public class CreatedUploadRequest
{
    public string Token { get; set; } = "";
}

public class UploadRequestPage
{
    public List<UploadRequestDetails> Items { get; set; } = [];
    public bool HasNext { get; set; }
    public bool EmailEnabled { get; set; }
}

public class UploadRequestPreview
{
    public string Label { get; set; } = "";
    public string? CorrectionInstructions { get; set; }
}
