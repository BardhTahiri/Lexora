using Lexora.Application.Service;
using Lexora.Domain.DTOs;
using Lexora.Infrastructure.Hosting;
using Microsoft.AspNetCore.Mvc;

namespace Lexora.Api.Controllers;

[ApiController, Route("api/matters/{matterId:guid}/upload-requests")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class UploadRequestsController(UploadRequestService requests) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid matterId, CancellationToken ct, [FromQuery] int page = 1) =>
        (await requests.ListAsync(matterId, page, ct)).ToActionResult();

    [HttpPost, RequestSizeLimit(2048)]
    public async Task<IActionResult> Create(Guid matterId, UploadRequestInput input, CancellationToken ct) =>
        (await requests.CreateAsync(matterId, input.Label, input.Email, ct)).ToActionResult();

    [HttpPost("{id:guid}/revoke")]
    public async Task<IActionResult> Revoke(Guid matterId, Guid id, CancellationToken ct) =>
        (await requests.RevokeAsync(matterId, id, ct)).ToActionResult();

    [HttpPost("{id:guid}/review"), RequestSizeLimit(8192)]
    public async Task<IActionResult> Review(Guid matterId, Guid id, UploadReviewInput input, CancellationToken ct) =>
        (await requests.ReviewAsync(matterId, id, input, ct)).ToActionResult();
}
