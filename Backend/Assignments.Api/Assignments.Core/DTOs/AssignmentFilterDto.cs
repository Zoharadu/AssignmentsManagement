using System.ComponentModel.DataAnnotations;

namespace Assignments.Core.DTOs;

public sealed class AssignmentFilterDto
{
    public bool IncludeArchived { get; init; }

    [Range(1, int.MaxValue)]
    public int? TaskTypeId { get; init; }

    public bool? IsCompleted { get; init; }
}
