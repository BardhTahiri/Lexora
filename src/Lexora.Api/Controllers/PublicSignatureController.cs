using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Infrastructure.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace Lexora.Api.Controllers;

[ApiController, Route("api/public/signature")]
[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PublicSignatureController : ControllerBase
{
    private readonly IPublicSignatureService signatures;
    public PublicSignatureController(IPublicSignatureService signatures) { this.signatures = signatures; }
    [HttpPost("inspect"), IgnoreAntiforgeryToken, RequestSizeLimit(1024)]
    [EnableRateLimiting("public-link")]
    public async Task<IActionResult> Inspect(InspectSignatureInput input, CancellationToken ct) =>
        (await signatures.InspectAsync(input.Token, ct)).ToActionResult();

    [HttpPost("pdf"), IgnoreAntiforgeryToken, RequestSizeLimit(1024)]
    [EnableRateLimiting("public-link")]
    public async Task<IActionResult> Download(InspectSignatureInput input, CancellationToken ct)
    {
        Response.Headers["Content-Security-Policy"] = "sandbox; default-src 'none'";
        return (await signatures.DownloadAsync(input.Token, ct)).ToActionResult();
    }

    [HttpPost("start"), IgnoreAntiforgeryToken, RequestSizeLimit(1024)]
    [EnableRateLimiting("public-link")]
    public async Task<IActionResult> Start(InspectSignatureInput input, CancellationToken ct) =>
        (await signatures.StartAsync(input.Token, ct)).ToActionResult();

    [HttpPost("complete"), IgnoreAntiforgeryToken, RequestSizeLimit(2048)]
    [EnableRateLimiting("public-link")]
    public async Task<IActionResult> Complete(CompleteSignatureInput input, CancellationToken ct) =>
        (await signatures.CompleteAsync(input, ct)).ToActionResult();
}
