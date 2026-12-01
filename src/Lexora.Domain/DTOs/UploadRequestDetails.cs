namespace Lexora.Domain.DTOs;

public class UploadRequestInput
{
    public string? Label { get; set; }
}

public class UploadRequestDetails
{
    public Guid Id { get; set; }
    public string Label { get; set; } = "";
    public DateTimeOffset ExpiresAt { get; set; }
    public string Status { get; set; } = "";
    public Guid? DocumentId { get; set; }
}

public class CreatedUploadRequest
{
    public string Token { get; set; } = "";
}

public class UploadRequestPage
{
    public List<UploadRequestDetails> Items { get; set; } = [];
    public bool HasNext { get; set; }
}

public class UploadRequestPreview
{
    public string Label { get; set; } = "";
}
