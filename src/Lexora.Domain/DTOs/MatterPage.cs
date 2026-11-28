namespace Lexora.Domain.DTOs;

public class MatterPage
{
    public required List<MatterSummary> Items { get; set; }
    public bool HasNext { get; set; }
}
