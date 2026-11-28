using System.ComponentModel.DataAnnotations;
using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;

namespace Lexora.Application.Service;

public class AuthService : IAuthService
{
    private readonly IIdentitySession sessions;

    public AuthService(IIdentitySession sessions)
    {
        this.sessions = sessions;
    }

    public Task<AdminProfile?> SignInAsync(LoginRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        // Validate here as well as at the HTTP boundary for non-HTTP callers.
        if (!Validator.TryValidateObject(request, new ValidationContext(request), null, true))
            return Task.FromResult<AdminProfile?>(null);
        return sessions.SignInAsync(request.Email.Trim(), request.Password, "Admin");
    }

    public Task SignOutAsync(string userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        return sessions.SignOutAsync(userId);
    }
}
