namespace Lexora.Domain.DTOs;

public class MatterTaskDetails
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}

public class MatterTaskPage
{
    public List<MatterTaskDetails> Items { get; set; } = [];
    public bool HasNext { get; set; }
}
