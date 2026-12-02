using Lexora.Application.Service;
using Lexora.Infrastructure.Hosting;
using Microsoft.AspNetCore.Mvc;

namespace Lexora.Api.Controllers;

[ApiController, Route("api/matters/{matterId:guid}/activity")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class MatterActivityController(MatterActivityService activity) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid matterId, CancellationToken ct, [FromQuery] int page = 1) =>
        (await activity.ListAsync(matterId, page, ct)).ToActionResult();
}
