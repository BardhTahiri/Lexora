using Microsoft.AspNetCore.Identity;

namespace Lexora.Infrastructure.Persistence;

public sealed class AdminUser : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }
}
