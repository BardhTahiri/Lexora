using Microsoft.AspNetCore.Identity;

namespace Lexora.Infrastructure.Persistence;

public class AdminUser : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }
}
