using Lexora.Application.Dashboard;
using Microsoft.AspNetCore.Mvc;

namespace Lexora.Api.Controllers;

[ApiController, Route("api/dashboard")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DashboardController(IDashboardReader dashboard, TimeProvider clock) : ControllerBase
{
    [HttpGet, ProducesResponseType<WorkspaceDashboard>(200), ProducesResponseType<ProblemDetails>(401),
     ProducesResponseType<ProblemDetails>(403)]
    public Task<WorkspaceDashboard> Get(CancellationToken cancellationToken) =>
        dashboard.ReadAsync(DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime), cancellationToken);
}
