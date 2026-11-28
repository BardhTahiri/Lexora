using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Infrastructure.Hosting;
using Microsoft.AspNetCore.Mvc;

namespace Lexora.Api.Controllers;

[ApiController, Route("api/matters/{matterId:guid}/tasks")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class MatterTasksController : ControllerBase
{
    private readonly IMatterTaskService tasks;
    public MatterTasksController(IMatterTaskService tasks) { this.tasks = tasks; }

    [HttpGet]
    public async Task<IActionResult> List(Guid matterId, CancellationToken ct, [FromQuery] int page = 1) =>
        (await tasks.ListAsync(matterId, page, ct)).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> Create(Guid matterId, MatterTaskInput input, CancellationToken ct) =>
        (await tasks.CreateAsync(matterId, input, ct)).ToActionResult();

    [HttpPut("{id:guid}/completion")]
    public async Task<IActionResult> SetCompleted(Guid matterId, Guid id, TaskCompletionInput input, CancellationToken ct) =>
        (await tasks.SetCompletedAsync(matterId, id, input, ct)).ToActionResult();
}
