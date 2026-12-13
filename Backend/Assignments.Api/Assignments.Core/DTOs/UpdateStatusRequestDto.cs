using System.ComponentModel.DataAnnotations;

namespace Assignments.Core.DTOs;

public sealed class UpdateStatusRequestDto
{
    [Required]
    public bool? IsCompleted { get; init; }
}
