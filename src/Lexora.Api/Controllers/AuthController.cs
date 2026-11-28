using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Lexora.Application.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Lexora.Api.Controllers;

public sealed record LoginRequest([Required, EmailAddress, MaxLength(254)] string Email,
    [Required, MaxLength(256)] string Password);
public sealed record CsrfToken(string Token);

[ApiController, Route("api/auth"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(IAdminSession sessions) : ControllerBase
{
    [AllowAnonymous, HttpGet("csrf")]
    public ActionResult<CsrfToken> Csrf([FromServices] IAntiforgery antiforgery) =>
        new CsrfToken(antiforgery.GetAndStoreTokens(HttpContext).RequestToken!);

    [AllowAnonymous, EnableRateLimiting("login"), HttpPost("login"), RequestSizeLimit(4096)]
    [ProducesResponseType<AdminProfile>(200), ProducesResponseType<ProblemDetails>(400),
     ProducesResponseType<ProblemDetails>(401), ProducesResponseType<ProblemDetails>(429)]
    public async Task<ActionResult<AdminProfile>> Login(LoginRequest request)
    {
        var admin = await sessions.SignInAsync(request.Email, request.Password);
        if (admin is null) return Problem(statusCode: 401, title: "Unable to sign in with those credentials.");
        return Ok(admin);
    }

    [HttpGet("session"), ProducesResponseType<AdminProfile>(200), ProducesResponseType<ProblemDetails>(401)]
    public ActionResult<AdminProfile> Session() =>
        new AdminProfile(User.FindFirstValue("display_name")!, User.FindFirstValue(ClaimTypes.Email)!);

    [HttpPost("logout"), ProducesResponseType(204), ProducesResponseType<ProblemDetails>(400),
     ProducesResponseType<ProblemDetails>(401)]
    public async Task<IActionResult> Logout()
    {
        await sessions.SignOutAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return NoContent();
    }
}
