using System.ComponentModel.DataAnnotations;

namespace Lexora.Domain.DTOs;

public class MatterNoteInput
{
    [Required, MaxLength(4000)]
    public string Body { get; set; } = "";
}
