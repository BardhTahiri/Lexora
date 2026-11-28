using Lexora.Domain.DTOs;
namespace Lexora.Application.Interfaces;
public interface IAuthService
{
    Task<AdminProfile?> SignInAsync(LoginRequest request);
    Task SignOutAsync(string userId);
}
