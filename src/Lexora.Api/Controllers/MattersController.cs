using System.ComponentModel.DataAnnotations;
using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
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

    [HttpPost, ProducesResponseType<Guid>(201), ProducesResponseType<ValidationProblemDetails>(400),
        ProducesResponseType<ProblemDetails>(404)]
    public async Task<IActionResult> Open(Guid clientId, OpenMatterInput input, CancellationToken ct)
    {
        try
        {
            var id = await matters.OpenAsync(clientId, input, ct);
            if (id is null) return NotFound();
            return StatusCode(201, id.Value);
        }
        catch (ValidationException error)
        {
            ModelState.AddModelError(nameof(input.Deadline), error.Message);
            return ValidationProblem(ModelState);
        }
    }

    [HttpPost("/api/matters/{id:guid}/archive"), ProducesResponseType(204), ProducesResponseType<ProblemDetails>(404)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct)
    {
        if (!await matters.ArchiveAsync(id, ct)) return NotFound();
        return NoContent();
    }

    [HttpPut("/api/matters/{id:guid}"), ProducesResponseType(204),
        ProducesResponseType<ValidationProblemDetails>(400), ProducesResponseType<ProblemDetails>(404)]
    public async Task<IActionResult> Edit(Guid id, EditMatterInput input, CancellationToken ct)
    {
        try
        {
            if (!await matters.EditAsync(id, input, ct)) return NotFound();
            return NoContent();
        }
        catch (ValidationException error)
        {
            ModelState.AddModelError(string.Empty, error.Message);
            return ValidationProblem(ModelState);
        }
    }
}
