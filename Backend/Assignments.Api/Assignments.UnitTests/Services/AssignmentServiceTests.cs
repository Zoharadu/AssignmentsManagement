using Assignments.Core.DTOs;
using Assignments.Core.Entities;
using Assignments.Core.Exceptions;
using Assignments.Core.Interfaces;
using Assignments.Core.Services;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Xunit;

namespace Assignments.UnitTests.Services;

public sealed class AssignmentServiceTests
{
    private static readonly DateTimeOffset FixedUtcNow =
        new(2026, 2, 10, 12, 30, 0, TimeSpan.Zero);

    [Fact]
    public async Task CreateAsync_FutureStartDate_AddsAndSavesAssignmentAndReturnsResponse()
    {
        var cancellationToken = new CancellationTokenSource().Token;
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);
        var request = CreateValidRequest();
        var expectedResponse = CreateResponse(id: 42, name: request.Name!);
        Assignment? addedAssignment = null;

        taskTypeRepository
            .Setup(repository => repository.ExistsAsync(request.TaskTypeId!.Value, cancellationToken))
            .ReturnsAsync(true);
        assignmentRepository
            .Setup(repository => repository.AddAsync(It.IsAny<Assignment>(), cancellationToken))
            .Callback<Assignment, CancellationToken>((assignment, _) => addedAssignment = assignment)
            .Returns(Task.CompletedTask);
        assignmentRepository
            .Setup(repository => repository.SaveChangesAsync(cancellationToken))
            .ReturnsAsync(1);
        assignmentRepository
            .Setup(repository => repository.GetResponseByIdAsync(It.IsAny<int>(), cancellationToken))
            .ReturnsAsync(expectedResponse);

        var service = CreateService(assignmentRepository, taskTypeRepository);
        var result = await service.CreateAsync(request, cancellationToken);

        Assert.Same(expectedResponse, result);
        Assert.NotNull(addedAssignment);
        Assert.Equal(request.Name, addedAssignment.Name);
        Assert.Equal(request.StartDate, addedAssignment.StartDate);
        Assert.Equal(request.TaskTypeId, addedAssignment.TaskTypeId);
        Assert.Equal(request.Description, addedAssignment.Description);
        Assert.Equal(request.IsRecurring, addedAssignment.IsRecurring);
        Assert.Equal(FixedUtcNow.UtcDateTime, addedAssignment.CreatedAt);
        assignmentRepository.Verify(
            repository => repository.AddAsync(addedAssignment, cancellationToken),
            Times.Once);
        assignmentRepository.Verify(
            repository => repository.SaveChangesAsync(cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_PastStartDate_ThrowsBusinessValidationExceptionWithoutRepositoryCalls()
    {
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);
        var request = CreateValidRequest(startDate: new DateOnly(2026, 2, 9));
        var service = CreateService(assignmentRepository, taskTypeRepository);

        var exception = await Assert.ThrowsAsync<BusinessValidationException>(
            () => service.CreateAsync(request));

        Assert.Contains("today's date in Israel", exception.Message);
        assignmentRepository.VerifyNoOtherCalls();
        taskTypeRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateAsync_TodayStartDate_AddsAndSavesAssignment()
    {
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);
        var request = CreateValidRequest(startDate: new DateOnly(2026, 2, 10));
        var expectedResponse = CreateResponse(id: 43, name: request.Name!);

        taskTypeRepository
            .Setup(repository => repository.ExistsAsync(request.TaskTypeId!.Value, default))
            .ReturnsAsync(true);
        assignmentRepository
            .Setup(repository => repository.AddAsync(It.IsAny<Assignment>(), default))
            .Returns(Task.CompletedTask);
        assignmentRepository
            .Setup(repository => repository.SaveChangesAsync(default))
            .ReturnsAsync(1);
        assignmentRepository
            .Setup(repository => repository.GetResponseByIdAsync(It.IsAny<int>(), default))
            .ReturnsAsync(expectedResponse);

        var service = CreateService(assignmentRepository, taskTypeRepository);
        var result = await service.CreateAsync(request);

        Assert.Same(expectedResponse, result);
        assignmentRepository.Verify(
            repository => repository.AddAsync(
                It.Is<Assignment>(assignment => assignment.StartDate == request.StartDate),
                default),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_MissingName_ThrowsBusinessValidationExceptionWithoutRepositoryCalls()
    {
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);
        var request = CreateValidRequest(name: null);
        var service = CreateService(assignmentRepository, taskTypeRepository);

        await Assert.ThrowsAsync<BusinessValidationException>(
            () => service.CreateAsync(request));

        assignmentRepository.VerifyNoOtherCalls();
        taskTypeRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateAsync_MissingTaskType_ThrowsBusinessValidationExceptionWithoutSaving()
    {
        var cancellationToken = new CancellationTokenSource().Token;
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);
        var request = CreateValidRequest();

        taskTypeRepository
            .Setup(repository => repository.ExistsAsync(request.TaskTypeId!.Value, cancellationToken))
            .ReturnsAsync(false);

        var service = CreateService(assignmentRepository, taskTypeRepository);

        await Assert.ThrowsAsync<BusinessValidationException>(
            () => service.CreateAsync(request, cancellationToken));

        assignmentRepository.Verify(
            repository => repository.AddAsync(It.IsAny<Assignment>(), It.IsAny<CancellationToken>()),
            Times.Never);
        assignmentRepository.Verify(
            repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_MissingAssignment_ThrowsNotFoundExceptionWithoutSaving()
    {
        var cancellationToken = new CancellationTokenSource().Token;
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);
        var request = CreateValidUpdateRequest();

        assignmentRepository
            .Setup(repository => repository.GetByIdAsync(99, cancellationToken))
            .ReturnsAsync((Assignment?)null);

        var service = CreateService(assignmentRepository, taskTypeRepository);

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.UpdateAsync(99, request, cancellationToken));

        assignmentRepository.Verify(
            repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
        taskTypeRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateAsync_ChangedDetails_SavesAndReturnsUpdatedResponse()
    {
        var cancellationToken = new CancellationTokenSource().Token;
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);
        var assignment = CreateAssignment(name: "Original name");
        var request = CreateValidUpdateRequest(name: "Updated name");
        var expectedResponse = CreateResponse(id: 1, name: request.Name!);

        assignmentRepository
            .Setup(repository => repository.GetByIdAsync(1, cancellationToken))
            .ReturnsAsync(assignment);
        assignmentRepository
            .Setup(repository => repository.SaveChangesAsync(cancellationToken))
            .ReturnsAsync(1);
        assignmentRepository
            .Setup(repository => repository.GetResponseByIdAsync(1, cancellationToken))
            .ReturnsAsync(expectedResponse);

        var service = CreateService(assignmentRepository, taskTypeRepository);
        var result = await service.UpdateAsync(1, request, cancellationToken);

        Assert.Same(expectedResponse, result);
        Assert.Equal(request.Name, assignment.Name);
        Assert.Equal(FixedUtcNow.UtcDateTime, assignment.UpdatedAt);
        assignmentRepository.Verify(
            repository => repository.SaveChangesAsync(cancellationToken),
            Times.Once);
        taskTypeRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateAsync_UnchangedDetails_DoesNotSaveAndReturnsResponse()
    {
        var cancellationToken = new CancellationTokenSource().Token;
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);
        var assignment = CreateAssignment();
        var request = CreateValidUpdateRequest();
        var expectedResponse = CreateResponse(id: 1, name: assignment.Name);

        assignmentRepository
            .Setup(repository => repository.GetByIdAsync(1, cancellationToken))
            .ReturnsAsync(assignment);
        assignmentRepository
            .Setup(repository => repository.GetResponseByIdAsync(1, cancellationToken))
            .ReturnsAsync(expectedResponse);

        var service = CreateService(assignmentRepository, taskTypeRepository);
        var result = await service.UpdateAsync(1, request, cancellationToken);

        Assert.Same(expectedResponse, result);
        Assert.Null(assignment.UpdatedAt);
        assignmentRepository.Verify(
            repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
        taskTypeRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateAsync_OldUnchangedStartDate_SavesOtherChanges()
    {
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);
        var oldStartDate = new DateOnly(2026, 2, 1);
        var assignment = CreateAssignment(name: "Original name", startDate: oldStartDate);
        var request = CreateValidUpdateRequest(name: "Updated name", startDate: oldStartDate);
        var expectedResponse = CreateResponse(id: 1, name: request.Name!);

        assignmentRepository
            .Setup(repository => repository.GetByIdAsync(1, default))
            .ReturnsAsync(assignment);
        assignmentRepository
            .Setup(repository => repository.SaveChangesAsync(default))
            .ReturnsAsync(1);
        assignmentRepository
            .Setup(repository => repository.GetResponseByIdAsync(1, default))
            .ReturnsAsync(expectedResponse);

        var service = CreateService(assignmentRepository, taskTypeRepository);
        var result = await service.UpdateAsync(1, request);

        Assert.Same(expectedResponse, result);
        Assert.Equal(oldStartDate, assignment.StartDate);
        Assert.Equal("Updated name", assignment.Name);
        assignmentRepository.Verify(
            repository => repository.SaveChangesAsync(default),
            Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ChangedStartDateInPast_ThrowsBusinessValidationExceptionWithoutSaving()
    {
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);
        var assignment = CreateAssignment();
        var request = CreateValidUpdateRequest(startDate: new DateOnly(2026, 2, 9));

        assignmentRepository
            .Setup(repository => repository.GetByIdAsync(1, default))
            .ReturnsAsync(assignment);

        var service = CreateService(assignmentRepository, taskTypeRepository);

        await Assert.ThrowsAsync<BusinessValidationException>(
            () => service.UpdateAsync(1, request));

        Assert.Equal(new DateOnly(2026, 2, 15), assignment.StartDate);
        assignmentRepository.Verify(
            repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_CompletedAssignmentStartAfterEndDate_ThrowsBusinessValidationException()
    {
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);
        var assignment = CreateAssignment(startDate: new DateOnly(2026, 2, 10));
        assignment.MarkCompleted(FixedUtcNow.UtcDateTime);
        var request = CreateValidUpdateRequest(startDate: new DateOnly(2026, 2, 11));

        assignmentRepository
            .Setup(repository => repository.GetByIdAsync(1, default))
            .ReturnsAsync(assignment);

        var service = CreateService(assignmentRepository, taskTypeRepository);

        await Assert.ThrowsAsync<BusinessValidationException>(
            () => service.UpdateAsync(1, request));

        Assert.Equal(new DateOnly(2026, 2, 10), assignment.StartDate);
        assignmentRepository.Verify(
            repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateStatusAsync_IncompleteAssignment_CompletesSavesAndReturnsResponse()
    {
        var cancellationToken = new CancellationTokenSource().Token;
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);
        var assignment = CreateAssignment(startDate: new DateOnly(2026, 2, 10));
        var request = new UpdateStatusRequestDto { IsCompleted = true };
        var expectedResponse = CreateResponse(id: 1, name: assignment.Name, isCompleted: true);

        assignmentRepository
            .Setup(repository => repository.GetByIdAsync(1, cancellationToken))
            .ReturnsAsync(assignment);
        assignmentRepository
            .Setup(repository => repository.SaveChangesAsync(cancellationToken))
            .ReturnsAsync(1);
        assignmentRepository
            .Setup(repository => repository.GetResponseByIdAsync(1, cancellationToken))
            .ReturnsAsync(expectedResponse);

        var service = CreateService(assignmentRepository, taskTypeRepository);
        var result = await service.UpdateStatusAsync(1, request, cancellationToken);

        Assert.Same(expectedResponse, result);
        Assert.True(assignment.IsCompleted);
        Assert.Equal(FixedUtcNow.UtcDateTime, assignment.EndDate);
        assignmentRepository.Verify(
            repository => repository.SaveChangesAsync(cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task UpdateStatusAsync_BeforeStartDate_ThrowsBusinessValidationExceptionWithoutSaving()
    {
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);
        var assignment = CreateAssignment(startDate: new DateOnly(2026, 2, 11));
        var request = new UpdateStatusRequestDto { IsCompleted = true };

        assignmentRepository
            .Setup(repository => repository.GetByIdAsync(1, default))
            .ReturnsAsync(assignment);

        var service = CreateService(assignmentRepository, taskTypeRepository);

        await Assert.ThrowsAsync<BusinessValidationException>(
            () => service.UpdateStatusAsync(1, request));

        Assert.False(assignment.IsCompleted);
        Assert.Null(assignment.EndDate);
        assignmentRepository.Verify(
            repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateStatusAsync_AlreadyCompleted_DoesNotSaveOrReplaceEndDate()
    {
        var cancellationToken = new CancellationTokenSource().Token;
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);
        var assignment = CreateAssignment(startDate: new DateOnly(2026, 2, 9));
        var originalEndDate = FixedUtcNow.UtcDateTime.AddDays(-1);
        assignment.MarkCompleted(originalEndDate);
        var request = new UpdateStatusRequestDto { IsCompleted = true };
        var expectedResponse = CreateResponse(id: 1, name: assignment.Name, isCompleted: true);

        assignmentRepository
            .Setup(repository => repository.GetByIdAsync(1, cancellationToken))
            .ReturnsAsync(assignment);
        assignmentRepository
            .Setup(repository => repository.GetResponseByIdAsync(1, cancellationToken))
            .ReturnsAsync(expectedResponse);

        var service = CreateService(assignmentRepository, taskTypeRepository);
        var result = await service.UpdateStatusAsync(1, request, cancellationToken);

        Assert.Same(expectedResponse, result);
        Assert.Equal(originalEndDate, assignment.EndDate);
        assignmentRepository.Verify(
            repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_MissingAssignment_ThrowsNotFoundExceptionWithoutDeletingOrSaving()
    {
        var cancellationToken = new CancellationTokenSource().Token;
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);

        assignmentRepository
            .Setup(repository => repository.GetByIdAsync(77, cancellationToken))
            .ReturnsAsync((Assignment?)null);

        var service = CreateService(assignmentRepository, taskTypeRepository);

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.DeleteAsync(77, cancellationToken));

        assignmentRepository.Verify(
            repository => repository.Delete(It.IsAny<Assignment>()),
            Times.Never);
        assignmentRepository.Verify(
            repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_ExistingAssignment_DeletesAndSavesOnce()
    {
        var cancellationToken = new CancellationTokenSource().Token;
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);
        var assignment = CreateAssignment();

        assignmentRepository
            .Setup(repository => repository.GetByIdAsync(1, cancellationToken))
            .ReturnsAsync(assignment);
        assignmentRepository
            .Setup(repository => repository.Delete(assignment));
        assignmentRepository
            .Setup(repository => repository.SaveChangesAsync(cancellationToken))
            .ReturnsAsync(1);

        var service = CreateService(assignmentRepository, taskTypeRepository);
        await service.DeleteAsync(1, cancellationToken);

        assignmentRepository.Verify(repository => repository.Delete(assignment), Times.Once);
        assignmentRepository.Verify(
            repository => repository.SaveChangesAsync(cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task GetAllAsync_FilterProvided_PassesFilterAndCancellationTokenToRepository()
    {
        var cancellationToken = new CancellationTokenSource().Token;
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);
        var filter = new AssignmentFilterDto
        {
            IncludeArchived = true,
            TaskTypeId = 2,
            IsCompleted = false
        };
        IReadOnlyList<AssignmentResponseDto> expectedResponse =
            [CreateResponse(id: 2, name: "Filtered assignment")];

        assignmentRepository
            .Setup(repository => repository.GetAllAsync(filter, cancellationToken))
            .ReturnsAsync(expectedResponse);

        var service = CreateService(assignmentRepository, taskTypeRepository);
        var result = await service.GetAllAsync(filter, cancellationToken);

        Assert.Same(expectedResponse, result);
        assignmentRepository.Verify(
            repository => repository.GetAllAsync(filter, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task GetCompletedAsync_IncludeArchivedRequested_PassesCompletedFilterToRepository()
    {
        var cancellationToken = new CancellationTokenSource().Token;
        var assignmentRepository = new Mock<IAssignmentRepository>(MockBehavior.Strict);
        var taskTypeRepository = new Mock<ITaskTypeRepository>(MockBehavior.Strict);
        AssignmentFilterDto? capturedFilter = null;
        IReadOnlyList<AssignmentResponseDto> expectedResponse = [];

        assignmentRepository
            .Setup(repository => repository.GetAllAsync(
                It.IsAny<AssignmentFilterDto>(),
                cancellationToken))
            .Callback<AssignmentFilterDto, CancellationToken>(
                (filter, _) => capturedFilter = filter)
            .ReturnsAsync(expectedResponse);

        var service = CreateService(assignmentRepository, taskTypeRepository);
        var result = await service.GetCompletedAsync(true, cancellationToken);

        Assert.Same(expectedResponse, result);
        Assert.NotNull(capturedFilter);
        Assert.True(capturedFilter.IncludeArchived);
        Assert.Equal(true, capturedFilter.IsCompleted);
        Assert.Null(capturedFilter.TaskTypeId);
        assignmentRepository.Verify(
            repository => repository.GetAllAsync(
                It.IsAny<AssignmentFilterDto>(),
                cancellationToken),
            Times.Once);
    }

    private static AssignmentService CreateService(
        Mock<IAssignmentRepository> assignmentRepository,
        Mock<ITaskTypeRepository> taskTypeRepository)
    {
        return new AssignmentService(
            assignmentRepository.Object,
            taskTypeRepository.Object,
            new FakeTimeProvider(FixedUtcNow));
    }

    private static CreateAssignmentRequestDto CreateValidRequest(
        string? name = "Test assignment",
        DateOnly? startDate = null)
    {
        return new CreateAssignmentRequestDto
        {
            Name = name,
            StartDate = startDate ?? new DateOnly(2026, 2, 15),
            TaskTypeId = 1,
            Description = "Description",
            IsRecurring = true
        };
    }

    private static UpdateAssignmentRequestDto CreateValidUpdateRequest(
        string name = "Test assignment",
        DateOnly? startDate = null)
    {
        return new UpdateAssignmentRequestDto
        {
            Name = name,
            StartDate = startDate ?? new DateOnly(2026, 2, 15),
            TaskTypeId = 1,
            Description = "Description",
            IsRecurring = true
        };
    }

    private static Assignment CreateAssignment(
        string name = "Test assignment",
        DateOnly? startDate = null)
    {
        return new Assignment(
            name,
            startDate ?? new DateOnly(2026, 2, 15),
            1,
            FixedUtcNow.UtcDateTime.AddDays(-10),
            "Description",
            true);
    }

    private static AssignmentResponseDto CreateResponse(
        int id,
        string name,
        bool isCompleted = false)
    {
        return new AssignmentResponseDto
        {
            Id = id,
            Name = name,
            StartDate = new DateOnly(2026, 2, 15),
            TaskTypeId = 1,
            TaskTypeName = "Personal",
            Description = "Description",
            IsCompleted = isCompleted,
            IsRecurring = true,
            IsArchived = false
        };
    }
}
