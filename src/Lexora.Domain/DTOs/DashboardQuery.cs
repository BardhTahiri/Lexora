using Lexora.Domain.Matters;
namespace Lexora.Domain.DTOs;

public class DashboardQuery
{
    public DateOnly Today { get; set; }
    public DateOnly DueBefore { get; set; }
    public MatterStatus ExcludedStatus { get; set; }
    public int RecentLimit { get; set; }
    public int UpcomingLimit { get; set; }
}
