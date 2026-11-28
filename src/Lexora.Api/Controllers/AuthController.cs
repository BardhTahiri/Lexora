using System.Security.Claims;
using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Lexora.Api.Controllers;

[ApiController, Route("api/auth"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AuthController : ControllerBase
{
    private readonly IAuthService sessions;

    public AuthController(IAuthService sessions)
    {
        this.sessions = sessions;
    }

    [AllowAnonymous, HttpGet("csrf")]
    public ActionResult<CsrfToken> Csrf([FromServices] IAntiforgery antiforgery) =>
        new CsrfToken { Token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken! };

    [AllowAnonymous, EnableRateLimiting("login"), HttpPost("login"), RequestSizeLimit(4096)]
    public async Task<ActionResult<AdminProfile>> Login(LoginRequest request)
    {
        var admin = await sessions.SignInAsync(request);
        if (admin is null) return Problem(statusCode: 401, title: "Unable to sign in with those credentials.");
        return Ok(admin);
    }

    [HttpGet("session")]
    public ActionResult<AdminProfile> Session() =>
        new AdminProfile { DisplayName = User.FindFirstValue("display_name")!, Email = User.FindFirstValue(ClaimTypes.Email)! };

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await sessions.SignOutAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return NoContent();
    }
}
