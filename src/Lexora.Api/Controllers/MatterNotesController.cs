using System.Security.Claims;
using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Infrastructure.Hosting;
using Microsoft.AspNetCore.Mvc;

namespace Lexora.Api.Controllers;

[ApiController, Route("api/matters/{matterId:guid}/notes")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class MatterNotesController : ControllerBase
{
    private readonly IMatterNoteService notes;
    public MatterNotesController(IMatterNoteService notes) { this.notes = notes; }

    [HttpGet]
    public async Task<IActionResult> List(Guid matterId, CancellationToken ct, [FromQuery] int page = 1) =>
        (await notes.ListAsync(matterId, page, ct)).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> Create(Guid matterId, MatterNoteInput input, CancellationToken ct) =>
        (await notes.CreateAsync(matterId, input, User.FindFirstValue(ClaimTypes.NameIdentifier),
            User.FindFirstValue("display_name"), ct)).ToActionResult();
          
}
