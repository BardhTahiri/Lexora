using Lexora.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lexora.Api.Controllers;

[ApiController, AllowAnonymous, ApiExplorerSettings(IgnoreApi = true)]
public class HealthController : ControllerBase
{
    private readonly IWorkspaceHealth health;

    public HealthController(IWorkspaceHealth health)
    {
        this.health = health;
    }

    [HttpGet("/health/ready")]
    public async Task<IActionResult> Ready(CancellationToken cancellationToken)
    {
        if (!await health.IsReadyAsync(cancellationToken)) return StatusCode(503);
        return Ok(new { status = "ready" });
    }
}
