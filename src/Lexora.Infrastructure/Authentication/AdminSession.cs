using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace Lexora.Infrastructure.Authentication;

public class AdminSession : IIdentitySession
{
    private readonly UserManager<AdminUser> users;
    private readonly SignInManager<AdminUser> sessions;

    public AdminSession(UserManager<AdminUser> users, SignInManager<AdminUser> sessions)
    {
        this.users = users;
        this.sessions = sessions;
    }

    public async Task<AdminProfile?> SignInAsync(string email, string password, string requiredRole)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null || !await users.IsInRoleAsync(user, requiredRole)) return null;
        var result = await sessions.PasswordSignInAsync(user, password, isPersistent: false, lockoutOnFailure: true);
        return result.Succeeded ? new AdminProfile { DisplayName = user.DisplayName, Email = user.Email! } : null;
    }

    public async Task SignOutAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is not null && !(await users.UpdateSecurityStampAsync(user)).Succeeded)
            throw new InvalidOperationException("Could not revoke admin sessions.");
        await sessions.SignOutAsync();
    }
}
