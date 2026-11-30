using System.Security.Claims;
using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Infrastructure.Hosting;
using Microsoft.AspNetCore.Mvc;

namespace Lexora.Api.Controllers;

[ApiController, Route("api/matters/{matterId:guid}/documents/{documentId:guid}/admin-signature")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AdminSignaturesController : ControllerBase
{
    private readonly IAdminSignatureService signatures;
    public AdminSignaturesController(IAdminSignatureService signatures) { this.signatures = signatures; }

    [HttpPost]
    public async Task<IActionResult> Sign(Guid matterId, Guid documentId, AdminSignatureInput input, CancellationToken ct) =>
        (await signatures.SignAsync(matterId, documentId, input,
            User.FindFirstValue(ClaimTypes.NameIdentifier), User.FindFirstValue("display_name"), ct)).ToActionResult();

    [HttpGet]
    public async Task<IActionResult> Get(Guid matterId, Guid documentId, CancellationToken ct) =>
        (await signatures.GetAsync(matterId, documentId, ct)).ToActionResult();

    [HttpGet("pdf")]
    public async Task<IActionResult> Download(Guid matterId, Guid documentId, CancellationToken ct)
    {
        Response.Headers["Content-Security-Policy"] = "sandbox; default-src 'none'";
        return (await signatures.DownloadAsync(matterId, documentId, ct)).ToActionResult();
    }
}
