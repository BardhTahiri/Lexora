namespace Lexora.Application.Authentication;

public sealed record AdminProfile(string DisplayName, string Email);

public interface IAdminSession
{
    Task<AdminProfile?> SignInAsync(string email, string password);
    Task SignOutAsync(string userId);
}
