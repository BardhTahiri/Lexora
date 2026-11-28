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

    [HttpGet]
    public Task<WorkspaceDashboard> Get(CancellationToken cancellationToken) =>
        dashboard.GetAsync(cancellationToken);
}
