using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Infrastructure.Hosting;
using Microsoft.AspNetCore.Mvc;
namespace Lexora.Api.Controllers;

[ApiController, Route("api/matters/{matterId:guid}/documents/{documentId:guid}/signature-requests")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class SignatureRequestsController : ControllerBase
{
    private readonly ISignatureRequestService requests;
    public SignatureRequestsController(ISignatureRequestService requests) { this.requests = requests; }
    [HttpGet]
    public async Task<IActionResult> List(Guid matterId, Guid documentId, CancellationToken ct) => (await requests.ListAsync(matterId, documentId, ct)).ToActionResult();
    [HttpPost]
    public async Task<IActionResult> Create(Guid matterId, Guid documentId, CreateSignatureRequestInput input, CancellationToken ct) => (await requests.CreateAsync(matterId, documentId, input, ct)).ToActionResult();
    [HttpPost("{id:guid}/revoke")]
    public async Task<IActionResult> Revoke(Guid matterId, Guid documentId, Guid id, CancellationToken ct) => (await requests.RevokeAsync(matterId, documentId, id, ct)).ToActionResult();
    [HttpGet("{id:guid}/signed-pdf")]
    public async Task<IActionResult> Signed(Guid matterId, Guid documentId, Guid id, CancellationToken ct)
    {
        Response.Headers["Content-Security-Policy"] = "sandbox; default-src 'none'";
        return (await requests.SignedAsync(matterId, documentId, id, ct)).ToActionResult();
    }
}
