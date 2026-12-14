using Assignments.Core.Exceptions;
using Assignments.Core.Time;

namespace Assignments.Core.Entities;

public sealed class Assignment
{
    private static readonly TimeSpan AutoArchiveAge = TimeSpan.FromDays(7);

    public const int MaxNameLength = 200;

    public const int MaxDescriptionLength = 2_000;

    private Assignment()
    {
    }

    public Assignment(
        string name,
        DateOnly startDate,
        int taskTypeId,
        DateTime createdAtUtc,
        string? description = null,
        bool isRecurring = false)
    {
        Name = ValidateName(name);
        StartDate = startDate;
        TaskTypeId = ValidateTaskTypeId(taskTypeId);
        Description = ValidateDescription(description);
        IsRecurring = isRecurring;
        CreatedAt = ValidateUtcTimestamp(createdAtUtc, nameof(createdAtUtc));
    }

    public int Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public DateOnly StartDate { get; private set; }

    public DateTime? EndDate { get; private set; }

    public int TaskTypeId { get; private set; }

    public string? Description { get; private set; }

    public bool IsCompleted { get; private set; }

    public bool IsRecurring { get; private set; }

    public bool IsArchived { get; private set; }

    public bool AutoArchiveSuppressed { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? UpdatedAt { get; private set; }

    public TaskType TaskType { get; private set; } = null!;

    public bool UpdateDetails(
        string name,
        DateOnly startDate,
        int taskTypeId,
        string? description,
        bool isRecurring,
        DateTime updatedAtUtc)
    {
        var validatedName = ValidateName(name);
        var validatedTaskTypeId = ValidateTaskTypeId(taskTypeId);
        var validatedDescription = ValidateDescription(description);
        var validatedUpdatedAt = ValidateUtcTimestamp(updatedAtUtc, nameof(updatedAtUtc));

        if (startDate != StartDate &&
            IsCompleted &&
            EndDate.HasValue &&
            startDate > IsraelBusinessDate.FromUtc(EndDate.Value))
        {
            throw new BusinessValidationException(
                "A completed assignment cannot start after its completion date.");
        }

        if (Name == validatedName &&
            StartDate == startDate &&
            TaskTypeId == validatedTaskTypeId &&
            Description == validatedDescription &&
            IsRecurring == isRecurring)
        {
            return false;
        }

        Name = validatedName;
        StartDate = startDate;
        TaskTypeId = validatedTaskTypeId;
        Description = validatedDescription;
        IsRecurring = isRecurring;
        UpdatedAt = validatedUpdatedAt;

        return true;
    }

    public bool MarkCompleted(DateTime completedAtUtc)
    {
        if (IsCompleted)
        {
            return false;
        }

        var validatedCompletedAt = ValidateUtcTimestamp(completedAtUtc, nameof(completedAtUtc));

        if (IsraelBusinessDate.FromUtc(validatedCompletedAt) < StartDate)
        {
            throw new BusinessValidationException(
                "An assignment cannot be completed before its start date.");
        }

        IsCompleted = true;
        EndDate = validatedCompletedAt;
        UpdatedAt = validatedCompletedAt;

        return true;
    }

    public bool MarkIncomplete(DateTime updatedAtUtc)
    {
        if (!IsCompleted)
        {
            return false;
        }

        var validatedUpdatedAt = ValidateUtcTimestamp(updatedAtUtc, nameof(updatedAtUtc));

        IsCompleted = false;
        EndDate = null;
        AutoArchiveSuppressed = false;
        UpdatedAt = validatedUpdatedAt;

        return true;
    }

    public bool Archive(DateTime archivedAtUtc)
    {
        if (IsArchived)
        {
            return false;
        }

        var validatedArchivedAt = ValidateUtcTimestamp(archivedAtUtc, nameof(archivedAtUtc));

        IsArchived = true;
        UpdatedAt = validatedArchivedAt;

        return true;
    }

    public bool Restore(DateTime restoredAtUtc)
    {
        if (!IsArchived)
        {
            return false;
        }

        var validatedRestoredAt = ValidateUtcTimestamp(restoredAtUtc, nameof(restoredAtUtc));

        IsArchived = false;
        AutoArchiveSuppressed = IsCompleted;
        UpdatedAt = validatedRestoredAt;

        return true;
    }

    public bool CanBeAutomaticallyArchived(DateTime utcNow)
    {
        var validatedUtcNow = ValidateUtcTimestamp(utcNow, nameof(utcNow));

        return IsCompleted &&
               EndDate.HasValue &&
               !IsArchived &&
               !AutoArchiveSuppressed &&
               validatedUtcNow - EndDate.Value > AutoArchiveAge;
    }

    public bool ArchiveAutomatically(DateTime archivedAtUtc)
    {
        if (!CanBeAutomaticallyArchived(archivedAtUtc))
        {
            return false;
        }

        IsArchived = true;
        UpdatedAt = archivedAtUtc;

        return true;
    }

    private static string ValidateName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var trimmedName = name.Trim();

        if (trimmedName.Length > MaxNameLength)
        {
            throw new ArgumentException(
                $"Assignment name cannot exceed {MaxNameLength} characters.",
                nameof(name));
        }

        return trimmedName;
    }

    private static string? ValidateDescription(string? description)
    {
        if (description?.Length > MaxDescriptionLength)
        {
            throw new ArgumentException(
                $"Assignment description cannot exceed {MaxDescriptionLength} characters.",
                nameof(description));
        }

        return description;
    }

    private static int ValidateTaskTypeId(int taskTypeId)
    {
        if (taskTypeId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(taskTypeId),
                "Task type identifier must be greater than zero.");
        }

        return taskTypeId;
    }

    private static DateTime ValidateUtcTimestamp(DateTime timestamp, string parameterName)
    {
        if (timestamp.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be in UTC.", parameterName);
        }

        return timestamp;
    }
}
