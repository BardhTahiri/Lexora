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

    [HttpPost]
    public async Task<IActionResult> Open(Guid clientId, OpenMatterInput input, CancellationToken ct) =>
        (await matters.OpenAsync(clientId, input, ct)).ToActionResult();

    [HttpPut("/api/matters/{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, EditMatterInput input, CancellationToken ct) =>
        (await matters.EditAsync(id, input, ct)).ToActionResult();
}
