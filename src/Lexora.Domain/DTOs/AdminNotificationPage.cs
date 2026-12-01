namespace Lexora.Domain.DTOs;

public class AdminNotificationPage
{
    public List<AdminNotificationDetails> Items { get; set; } = [];
    public int UnreadCount { get; set; }
    public bool HasNext { get; set; }
}

public class AdminNotificationDetails
{
    public Guid Id { get; set; }
    public Guid MatterId { get; set; }
    public string MatterTitle { get; set; } = "";
    public string Kind { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
}
