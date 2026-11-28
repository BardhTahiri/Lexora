using System.ComponentModel.DataAnnotations;
using Lexora.Domain.Matters;

namespace Lexora.Domain.DTOs;

public class OpenMatterInput
{
    [Required, MaxLength(160)]
    public string Title { get; set; } = "";
    [Required, MaxLength(64)]
    public string Practice { get; set; } = "";
    [Required, MaxLength(1000)]
    public string Summary { get; set; } = "";
    [EnumDataType(typeof(MatterPriority))]
    public MatterPriority Priority { get; set; } = MatterPriority.Normal;
    public DateOnly? Deadline { get; set; }
}
