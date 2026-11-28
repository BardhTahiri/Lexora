using System.ComponentModel.DataAnnotations;

namespace Lexora.Domain.DTOs;

public class ClientInput
{
    [Required, MaxLength(160)]
    public string Name { get; set; } = "";
}
