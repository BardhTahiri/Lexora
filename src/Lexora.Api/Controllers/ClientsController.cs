using System.ComponentModel.DataAnnotations;
using Lexora.Infrastructure.Hosting;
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

    [HttpPost]
    public async Task<IActionResult> Create(ClientInput input, CancellationToken ct) =>
        (await clients.CreateAsync(input, ct)).ToActionResult();

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Rename(Guid id, ClientInput input, CancellationToken ct) =>
        (await clients.RenameAsync(id, input, ct)).ToActionResult();
}
