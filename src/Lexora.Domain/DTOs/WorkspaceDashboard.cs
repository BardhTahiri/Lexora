namespace Lexora.Domain.DTOs;

public class WorkspaceDashboard
{
    public DateOnly AsOf { get; set; }
    public int OpenMatters { get; set; }
    public int Clients { get; set; }
    public int DueInSevenDays { get; set; }
    public IReadOnlyList<MatterSummary> RecentMatters { get; set; } = Array.Empty<MatterSummary>();
    public IReadOnlyList<MatterSummary> UpcomingDeadlines { get; set; } = Array.Empty<MatterSummary>();
    public IReadOnlyList<PendingActionGroup> PendingActions { get; set; } = [];
}

public class PendingActionGroup
{
    public string Kind { get; set; } = "";
    public int Count { get; set; }
    public IReadOnlyList<PendingActionItem> Items { get; set; } = [];
}

public class PendingActionItem
{
    public Guid Id { get; set; }
    public Guid MatterId { get; set; }
    public string MatterTitle { get; set; } = "";
    public string Label { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
}
