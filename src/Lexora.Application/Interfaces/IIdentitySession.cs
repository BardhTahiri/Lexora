using Lexora.Domain.DTOs;
namespace Lexora.Application.Interfaces;
// Identity and cookie operations are implemented by Infrastructure.
public interface IIdentitySession
{
    Task<AdminProfile?> SignInAsync(string email, string password, string requiredRole);
    Task SignOutAsync(string userId);
}
