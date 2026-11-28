namespace Lexora.Domain.Matters;

public class MatterTask
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid MatterId { get; private set; }
    public string Title { get; private set; } = "";
    public DateOnly? DueDate { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    private MatterTask() { }

    public MatterTask(Guid matterId, string title, DateOnly? dueDate, DateTimeOffset createdAt)
    {
        if (matterId == Guid.Empty) throw new ArgumentException("A matter is required.", nameof(matterId));
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 160)
            throw new ArgumentException("A title of up to 160 characters is required.", nameof(title));
        MatterId = matterId;
        Title = title.Trim();
        DueDate = dueDate;
        CreatedAt = createdAt;
    }

    public void SetCompleted(bool completed, DateTimeOffset now)
    {
        CompletedAt = completed ? CompletedAt ?? now : null;
    }
}
