using System.Security.Claims;
using Lexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Lexora.Infrastructure.Authentication;

public class AdminClaimsFactory : UserClaimsPrincipalFactory<AdminUser, IdentityRole<Guid>>
{
    public AdminClaimsFactory(UserManager<AdminUser> users, RoleManager<IdentityRole<Guid>> roles,
        IOptions<IdentityOptions> options) : base(users, roles, options)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AdminUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim("display_name", user.DisplayName));
        return identity;
    }
}
