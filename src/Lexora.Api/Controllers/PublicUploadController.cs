using Lexora.Application.Service;
using Lexora.Domain.DTOs;
using Lexora.Infrastructure.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Lexora.Api.Controllers;

[ApiController, Route("api/public/upload")]
[AllowAnonymous, IgnoreAntiforgeryToken, EnableRateLimiting("public-link")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PublicUploadController(UploadRequestService requests) : ControllerBase
{
    [HttpPost("inspect"), RequestSizeLimit(1024)]
    public async Task<IActionResult> Inspect(InspectSignatureInput input, CancellationToken ct) =>
        (await requests.InspectAsync(input.Token, ct)).ToActionResult();

    [HttpPost, RequestSizeLimit(6 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<IActionResult> Submit([FromForm] string? token, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return (await requests.SubmitAsync(token, file.FileName, stream, ct)).ToActionResult();
    }
}
