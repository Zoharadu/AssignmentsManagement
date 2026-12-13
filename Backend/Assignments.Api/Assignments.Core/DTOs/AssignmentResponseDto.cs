namespace Assignments.Core.DTOs;

public sealed class AssignmentResponseDto
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public DateOnly StartDate { get; init; }

    public DateTime? EndDate { get; init; }

    public int TaskTypeId { get; init; }

    public string TaskTypeName { get; init; } = string.Empty;

    public string? Description { get; init; }

    public bool IsCompleted { get; init; }

    public bool IsRecurring { get; init; }

    public bool IsArchived { get; init; }
}
