using System.ComponentModel.DataAnnotations;
using Assignments.Core.Entities;

namespace Assignments.Core.DTOs;

public sealed class UpdateAssignmentRequestDto
{
    [Required]
    [StringLength(Assignment.MaxNameLength, MinimumLength = 1)]
    public string? Name { get; init; }

    [Required]
    public DateOnly? StartDate { get; init; }

    [Required]
    [Range(1, int.MaxValue)]
    public int? TaskTypeId { get; init; }

    [StringLength(Assignment.MaxDescriptionLength)]
    public string? Description { get; init; }

    public bool IsRecurring { get; init; }
}
