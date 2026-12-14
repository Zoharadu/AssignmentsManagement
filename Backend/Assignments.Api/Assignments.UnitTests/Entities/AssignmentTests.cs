using Assignments.Core.Entities;
using Assignments.Core.Exceptions;
using Xunit;

namespace Assignments.UnitTests.Entities;

public sealed class AssignmentTests
{
    private static readonly DateTime CreatedAtUtc =
        new(2026, 1, 1, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void MarkCompleted_OnStartDate_SetsCompletedStateAndEndDate()
    {
        var assignment = CreateAssignment();
        var completedAtUtc = CreatedAtUtc.AddHours(2);

        var wasChanged = assignment.MarkCompleted(completedAtUtc);

        Assert.True(wasChanged);
        Assert.True(assignment.IsCompleted);
        Assert.Equal(completedAtUtc, assignment.EndDate);
        Assert.Equal(completedAtUtc, assignment.UpdatedAt);
    }

    [Fact]
    public void MarkCompleted_BeforeStartDate_ThrowsBusinessValidationException()
    {
        var assignment = CreateAssignment(new DateOnly(2026, 1, 2));

        var exception = Assert.Throws<BusinessValidationException>(
            () => assignment.MarkCompleted(CreatedAtUtc.AddHours(2)));

        Assert.Contains("before its start date", exception.Message);
        Assert.False(assignment.IsCompleted);
        Assert.Null(assignment.EndDate);
        Assert.Null(assignment.UpdatedAt);
    }

    [Fact]
    public void MarkCompleted_AlreadyCompleted_PreservesOriginalEndDate()
    {
        var assignment = CreateAssignment();
        var originalCompletedAtUtc = CreatedAtUtc.AddHours(2);
        assignment.MarkCompleted(originalCompletedAtUtc);

        var wasChanged = assignment.MarkCompleted(originalCompletedAtUtc.AddDays(1));

        Assert.False(wasChanged);
        Assert.Equal(originalCompletedAtUtc, assignment.EndDate);
        Assert.Equal(originalCompletedAtUtc, assignment.UpdatedAt);
    }

    [Fact]
    public void MarkIncomplete_CompletedAssignment_ClearsEndDate()
    {
        var assignment = CreateAssignment();
        assignment.MarkCompleted(CreatedAtUtc.AddHours(2));
        var reopenedAtUtc = CreatedAtUtc.AddDays(1);

        var wasChanged = assignment.MarkIncomplete(reopenedAtUtc);

        Assert.True(wasChanged);
        Assert.False(assignment.IsCompleted);
        Assert.Null(assignment.EndDate);
        Assert.Equal(reopenedAtUtc, assignment.UpdatedAt);
    }

    [Fact]
    public void Archive_IncompleteAssignment_ArchivesWithoutChangingCompletionState()
    {
        var assignment = CreateAssignment();
        var archivedAtUtc = CreatedAtUtc.AddDays(1);

        var wasChanged = assignment.Archive(archivedAtUtc);

        Assert.True(wasChanged);
        Assert.True(assignment.IsArchived);
        Assert.False(assignment.IsCompleted);
        Assert.Null(assignment.EndDate);
        Assert.Equal(archivedAtUtc, assignment.UpdatedAt);
    }

    [Fact]
    public void Restore_CompletedAssignment_SuppressesAutomaticArchiving()
    {
        var assignment = CreateAssignment();
        var completedAtUtc = CreatedAtUtc.AddHours(2);
        assignment.MarkCompleted(completedAtUtc);
        assignment.Archive(CreatedAtUtc.AddDays(8));

        var wasChanged = assignment.Restore(CreatedAtUtc.AddDays(9));

        Assert.True(wasChanged);
        Assert.False(assignment.IsArchived);
        Assert.True(assignment.IsCompleted);
        Assert.True(assignment.AutoArchiveSuppressed);
        Assert.Equal(completedAtUtc, assignment.EndDate);
        Assert.False(assignment.CanBeAutomaticallyArchived(CreatedAtUtc.AddDays(30)));
    }

    [Fact]
    public void MarkIncomplete_RestoredCompletedAssignment_ClearsAutoArchiveSuppression()
    {
        var assignment = CreateAssignment();
        assignment.MarkCompleted(CreatedAtUtc.AddHours(2));
        assignment.Archive(CreatedAtUtc.AddDays(8));
        assignment.Restore(CreatedAtUtc.AddDays(9));

        assignment.MarkIncomplete(CreatedAtUtc.AddDays(10));

        Assert.False(assignment.IsCompleted);
        Assert.False(assignment.AutoArchiveSuppressed);
        Assert.Null(assignment.EndDate);
    }

    [Fact]
    public void MarkCompleted_ReopenedAssignment_SetsNewEndDate()
    {
        var assignment = CreateAssignment();
        assignment.MarkCompleted(CreatedAtUtc.AddHours(2));
        assignment.MarkIncomplete(CreatedAtUtc.AddDays(1));
        var newCompletedAtUtc = CreatedAtUtc.AddDays(2);

        var wasChanged = assignment.MarkCompleted(newCompletedAtUtc);

        Assert.True(wasChanged);
        Assert.True(assignment.IsCompleted);
        Assert.Equal(newCompletedAtUtc, assignment.EndDate);
        Assert.Equal(newCompletedAtUtc, assignment.UpdatedAt);
    }

    [Fact]
    public void Archive_AlreadyArchived_DoesNotChangeUpdatedAt()
    {
        var assignment = CreateAssignment();
        var originalArchivedAtUtc = CreatedAtUtc.AddDays(1);
        assignment.Archive(originalArchivedAtUtc);

        var wasChanged = assignment.Archive(originalArchivedAtUtc.AddDays(1));

        Assert.False(wasChanged);
        Assert.Equal(originalArchivedAtUtc, assignment.UpdatedAt);
    }

    [Fact]
    public void UpdateDetails_CompletedAssignmentStartAfterEndDate_ThrowsBusinessValidationException()
    {
        var assignment = CreateAssignment();
        assignment.MarkCompleted(CreatedAtUtc.AddDays(1));

        var exception = Assert.Throws<BusinessValidationException>(() => assignment.UpdateDetails(
            assignment.Name,
            new DateOnly(2026, 1, 3),
            assignment.TaskTypeId,
            assignment.Description,
            assignment.IsRecurring,
            CreatedAtUtc.AddDays(2)));

        Assert.Contains("after its completion date", exception.Message);
        Assert.Equal(new DateOnly(2026, 1, 1), assignment.StartDate);
        Assert.Equal(CreatedAtUtc.AddDays(1), assignment.UpdatedAt);
    }

    [Theory]
    [InlineData(7, 0, false)]
    [InlineData(7, 1, true)]
    public void CanBeAutomaticallyArchived_ElapsedTime_ReturnsExpectedResult(
        int elapsedDays,
        long additionalTicks,
        bool expectedResult)
    {
        var assignment = CreateAssignment();
        var completedAtUtc = CreatedAtUtc.AddHours(2);
        assignment.MarkCompleted(completedAtUtc);
        var utcNow = completedAtUtc.AddDays(elapsedDays).AddTicks(additionalTicks);

        var result = assignment.CanBeAutomaticallyArchived(utcNow);

        Assert.Equal(expectedResult, result);
    }

    private static Assignment CreateAssignment(DateOnly? startDate = null)
    {
        return new Assignment(
            "Test assignment",
            startDate ?? new DateOnly(2026, 1, 1),
            1,
            CreatedAtUtc,
            "Description",
            false);
    }
}
