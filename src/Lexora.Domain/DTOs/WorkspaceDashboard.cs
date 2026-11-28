namespace Lexora.Domain.DTOs;

public class WorkspaceDashboard
{
    public DateOnly AsOf { get; set; }
    public int OpenMatters { get; set; }
    public int Clients { get; set; }
    public int DueInSevenDays { get; set; }
    public IReadOnlyList<MatterSummary> RecentMatters { get; set; } = Array.Empty<MatterSummary>();
    public IReadOnlyList<MatterSummary> UpcomingDeadlines { get; set; } = Array.Empty<MatterSummary>();
}
