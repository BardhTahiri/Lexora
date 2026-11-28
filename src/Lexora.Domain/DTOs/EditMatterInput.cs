using System.ComponentModel.DataAnnotations;
using Lexora.Domain.Matters;

namespace Lexora.Domain.DTOs;

public class EditMatterInput : OpenMatterInput
{
    [Required, EnumDataType(typeof(MatterStatus))]
    public MatterStatus? Status { get; set; }
}
