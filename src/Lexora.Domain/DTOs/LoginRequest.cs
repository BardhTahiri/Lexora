using System.ComponentModel.DataAnnotations;
namespace Lexora.Domain.DTOs;
public class LoginRequest
{
    [Required, EmailAddress, MaxLength(254)]
    public string Email { get; set; } = "";
    [Required, MaxLength(256)]
    public string Password { get; set; } = "";
}
