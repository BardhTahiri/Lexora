using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;

namespace Lexora.Application.Service;

public class DashboardService : IDashboardService
{
    private readonly IDashboardStore store;
    private readonly TimeProvider clock;

    public DashboardService(IDashboardStore store, TimeProvider clock)
    {
        this.store = store;
        this.clock = clock;
    }

    public Task<WorkspaceDashboard> GetAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var query = new DashboardQuery
        {
            Today = today,
            AsOf = now,
            DueBefore = today.AddDays(7),
            ExcludedStatus = MatterStatus.Closed,
            RecentLimit = 6,
            UpcomingLimit = 4
        };
        return store.ReadAsync(query, cancellationToken);
    }
}
