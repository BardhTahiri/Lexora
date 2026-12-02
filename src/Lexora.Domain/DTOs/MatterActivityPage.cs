namespace Lexora.Domain.DTOs;

public class MatterActivityPage
{
    public List<MatterActivityDetails> Items { get; set; } = [];
    public bool HasNext { get; set; }
}

public class MatterActivityDetails
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string? Label { get; set; }
}
