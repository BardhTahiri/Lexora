using Lexora.Domain.Matters;

namespace Lexora.Application.Dashboard;

public sealed record MatterSummary(Guid Id, string Reference, string Title, string Client,
    string Practice, string Summary, MatterStatus Status, MatterPriority Priority,
    DateTimeOffset OpenedAt, DateOnly? Deadline);

public sealed record WorkspaceDashboard(DateOnly AsOf, int OpenMatters, int Clients, int DueInSevenDays,
    IReadOnlyList<MatterSummary> RecentMatters, IReadOnlyList<MatterSummary> UpcomingDeadlines);

public interface IDashboardReader
{
    Task<WorkspaceDashboard> ReadAsync(DateOnly today, CancellationToken cancellationToken);
}
