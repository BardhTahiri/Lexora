namespace Lexora.Domain.Matters;

public class MatterActivity(Guid matterId, string kind, DateTimeOffset createdAt, string? label = null)
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid MatterId { get; private set; } = matterId;
    public string Kind { get; private set; } = kind;
    public DateTimeOffset CreatedAt { get; private set; } = createdAt;
    public string? Label { get; private set; } = label;
}
