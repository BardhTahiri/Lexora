using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Infrastructure.Hosting;
using Microsoft.AspNetCore.Mvc;

namespace Lexora.Api.Controllers;

[ApiController, Route("api/clients/{clientId:guid}/matters")]
public class MattersController : ControllerBase
{
    private readonly IMatterService matters;

    public MattersController(IMatterService matters)
    {
        this.matters = matters;
    }

    [HttpGet("/api/matters"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<MatterPage> Search([FromQuery] MatterSearch query, CancellationToken ct) =>
        matters.SearchAsync(query, ct);

    [HttpGet("/api/matters/{id:guid}"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) =>
        (await matters.GetAsync(id, ct)).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> Open(Guid clientId, OpenMatterInput input, CancellationToken ct) =>
        (await matters.OpenAsync(clientId, input, ct)).ToActionResult();

    [HttpPost("/api/matters/{id:guid}/archive")]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct) =>
        (await matters.ArchiveAsync(id, ct)).ToActionResult();

    [HttpPut("/api/matters/{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, EditMatterInput input, CancellationToken ct) =>
        (await matters.EditAsync(id, input, ct)).ToActionResult();
}
