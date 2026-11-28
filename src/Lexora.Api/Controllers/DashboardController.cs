using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Lexora.Api.Controllers;

[ApiController, Route("api/dashboard")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService dashboard;

    public DashboardController(IDashboardService dashboard)
    {
        this.dashboard = dashboard;
    }

    [HttpGet, ProducesResponseType<WorkspaceDashboard>(200), ProducesResponseType<ProblemDetails>(401),
     ProducesResponseType<ProblemDetails>(403)]
    public Task<WorkspaceDashboard> Get(CancellationToken cancellationToken) =>
        dashboard.GetAsync(cancellationToken);
}
