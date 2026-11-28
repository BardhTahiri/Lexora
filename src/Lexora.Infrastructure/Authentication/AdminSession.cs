using Lexora.Application.Authentication;
using Lexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace Lexora.Infrastructure.Authentication;

public sealed class AdminSession(UserManager<AdminUser> users, SignInManager<AdminUser> sessions) : IAdminSession
{
    public async Task<AdminProfile?> SignInAsync(string email, string password)
    {
        var user = await users.FindByEmailAsync(email.Trim());
        if (user is null || !await users.IsInRoleAsync(user, "Admin")) return null;
        var result = await sessions.PasswordSignInAsync(user, password, isPersistent: false, lockoutOnFailure: true);
        return result.Succeeded ? new AdminProfile(user.DisplayName, user.Email!) : null;
    }

    public async Task SignOutAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is not null && !(await users.UpdateSecurityStampAsync(user)).Succeeded)
            throw new InvalidOperationException("Could not revoke admin sessions.");
        await sessions.SignOutAsync();
    }
}
