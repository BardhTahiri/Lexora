namespace Lexora.Domain.Matters;

public enum MatterStatus { Open, InReview, Closed }
public enum MatterPriority { Normal, High }

public sealed class Matter
{
    private Matter() { }

    public Matter(Client client, string reference, string title, string practice, string summary,
        MatterStatus status, MatterPriority priority, DateTimeOffset openedAt, DateOnly? deadline)
    {
        ArgumentNullException.ThrowIfNull(client);
        Client = client;
        ClientId = client.Id;
        Reference = Required(reference, 24);
        Title = Required(title, 160);
        Practice = Required(practice, 64);
        Summary = Required(summary, 1000);
        if (!Enum.IsDefined(status) || !Enum.IsDefined(priority))
            throw new ArgumentException("Unknown matter status or priority.");
        Status = status;
        Priority = priority;
        OpenedAt = openedAt.ToUniversalTime();
        if (deadline < DateOnly.FromDateTime(OpenedAt.UtcDateTime))
            throw new ArgumentException("A deadline cannot precede opening.", nameof(deadline));
        Deadline = deadline;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ClientId { get; private set; }
    public Client Client { get; private set; } = null!;
    public string Reference { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public string Practice { get; private set; } = null!;
    public string Summary { get; private set; } = null!;
    public MatterStatus Status { get; private set; }
    public MatterPriority Priority { get; private set; }
    public DateTimeOffset OpenedAt { get; private set; }
    public DateOnly? Deadline { get; private set; }

    private static string Required(string value, int limit)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var text = value.Trim();
        if (text.Length > limit) throw new ArgumentOutOfRangeException(nameof(value));
        return text;
    }
}
