using System.ComponentModel.DataAnnotations;
using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Lexora.Api.Controllers;

[ApiController, Route("api/clients")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ClientsController : ControllerBase
{
    private readonly IClientService clients;

    public ClientsController(IClientService clients)
    {
        this.clients = clients;
    }

    [HttpGet]
    public Task<List<ClientDetails>> Search([FromQuery, MaxLength(160)] string? search,
        CancellationToken ct, [FromQuery, Range(1, 85000000)] int page = 1) =>
        clients.SearchAsync(search, page, ct);

    [HttpPost, ProducesResponseType<ClientDetails>(201), ProducesResponseType<ValidationProblemDetails>(400)]
    public async Task<IActionResult> Create(ClientInput input, CancellationToken ct) =>
        StatusCode(201, await clients.CreateAsync(input, ct));

    [HttpPut("{id:guid}"), ProducesResponseType(204), ProducesResponseType<ProblemDetails>(404),
        ProducesResponseType<ValidationProblemDetails>(400)]
    public async Task<IActionResult> Rename(Guid id, ClientInput input, CancellationToken ct)
    {
        if (!await clients.RenameAsync(id, input, ct)) return NotFound();
        return NoContent();
    }
}
