using System.ComponentModel.DataAnnotations;
using Lexora.Domain.Matters;

namespace Lexora.Domain.DTOs;

public class MatterSearch
{
    [MaxLength(160)]
    public string? Search { get; set; }
    [EnumDataType(typeof(MatterStatus))]
    public MatterStatus? Status { get; set; }
    [EnumDataType(typeof(MatterPriority))]
    public MatterPriority? Priority { get; set; }
    [EnumDataType(typeof(MatterSort))]
    public MatterSort Sort { get; set; }
    [Range(1, 85000000)]
    public int Page { get; set; } = 1;
}

public enum MatterSort { Newest, Oldest, Title, Deadline }
