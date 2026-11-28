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
}
