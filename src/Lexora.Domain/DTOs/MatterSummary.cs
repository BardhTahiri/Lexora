using Lexora.Domain.Matters;
namespace Lexora.Domain.DTOs;

public class MatterSummary
{
    public Guid Id { get; set; }
    public string Reference { get; set; } = "";
    public string Title { get; set; } = "";
    public string Client { get; set; } = "";
    public string Practice { get; set; } = "";
    public string Summary { get; set; } = "";
    public MatterStatus Status { get; set; }
    public MatterPriority Priority { get; set; }
    public DateTimeOffset OpenedAt { get; set; }
    public DateOnly? Deadline { get; set; }
}
