using System.ComponentModel.DataAnnotations;

namespace Lexora.Domain.DTOs;

public class MatterTaskInput
{
    [Required, MaxLength(160)]
    public string Title { get; set; } = "";
    public DateOnly? DueDate { get; set; }
}

public class TaskCompletionInput
{
    [Required]
    public bool? Completed { get; set; }
}
