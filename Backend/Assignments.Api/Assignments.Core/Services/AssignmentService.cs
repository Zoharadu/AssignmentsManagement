using System.ComponentModel.DataAnnotations;
using Assignments.Core.DTOs;
using Assignments.Core.Entities;
using Assignments.Core.Exceptions;
using Assignments.Core.Interfaces;
using Assignments.Core.Time;

namespace Assignments.Core.Services;

public sealed class AssignmentService(
    IAssignmentRepository assignmentRepository,
    ITaskTypeRepository taskTypeRepository,
    TimeProvider timeProvider) : IAssignmentService
{
    public Task<IReadOnlyList<AssignmentResponseDto>> GetAllAsync(
        AssignmentFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        ValidateDto(filter);
        return assignmentRepository.GetAllAsync(filter, cancellationToken);
    }

    public async Task<AssignmentResponseDto> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await GetRequiredResponseAsync(id, cancellationToken);
    }

    public Task<IReadOnlyList<AssignmentResponseDto>> GetCompletedAsync(
        bool includeArchived = false,
        CancellationToken cancellationToken = default)
    {
        var filter = new AssignmentFilterDto
        {
            IncludeArchived = includeArchived,
            IsCompleted = true
        };

        return assignmentRepository.GetAllAsync(filter, cancellationToken);
    }

    public async Task<AssignmentResponseDto> CreateAsync(
        CreateAssignmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ValidateDto(request);

        var utcNow = GetUtcNow();
        EnsureStartDateIsNotPast(request.StartDate!.Value, utcNow);
        var taskTypeId = request.TaskTypeId!.Value;
        await EnsureTaskTypeExistsAsync(taskTypeId, cancellationToken);

        var assignment = new Assignment(
            request.Name!,
            request.StartDate.Value,
            taskTypeId,
            utcNow,
            request.Description,
            request.IsRecurring);

        await assignmentRepository.AddAsync(assignment, cancellationToken);
        await assignmentRepository.SaveChangesAsync(cancellationToken);

        return await GetRequiredResponseAsync(assignment.Id, cancellationToken);
    }

    public async Task<AssignmentResponseDto> UpdateAsync(
        int id,
        UpdateAssignmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ValidateDto(request);

        var assignment = await GetRequiredAssignmentAsync(id, cancellationToken);
        var taskTypeId = request.TaskTypeId!.Value;
        var startDate = request.StartDate!.Value;
        var utcNow = GetUtcNow();

        if (startDate != assignment.StartDate)
        {
            EnsureStartDateIsNotPast(startDate, utcNow);
        }

        if (assignment.TaskTypeId != taskTypeId)
        {
            await EnsureTaskTypeExistsAsync(taskTypeId, cancellationToken);
        }

        var wasChanged = assignment.UpdateDetails(
            request.Name!,
            startDate,
            taskTypeId,
            request.Description,
            request.IsRecurring,
            utcNow);

        if (wasChanged)
        {
            await assignmentRepository.SaveChangesAsync(cancellationToken);
        }

        return await GetRequiredResponseAsync(id, cancellationToken);
    }

    public async Task<AssignmentResponseDto> UpdateStatusAsync(
        int id,
        UpdateStatusRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ValidateDto(request);

        var assignment = await GetRequiredAssignmentAsync(id, cancellationToken);
        var utcNow = GetUtcNow();

        var wasChanged = request.IsCompleted!.Value
            ? assignment.MarkCompleted(utcNow)
            : assignment.MarkIncomplete(utcNow);

        if (wasChanged)
        {
            await assignmentRepository.SaveChangesAsync(cancellationToken);
        }

        return await GetRequiredResponseAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var assignment = await GetRequiredAssignmentAsync(id, cancellationToken);

        assignmentRepository.Delete(assignment);
        await assignmentRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task<AssignmentResponseDto> ArchiveAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var assignment = await GetRequiredAssignmentAsync(id, cancellationToken);

        if (assignment.Archive(GetUtcNow()))
        {
            await assignmentRepository.SaveChangesAsync(cancellationToken);
        }

        return await GetRequiredResponseAsync(id, cancellationToken);
    }

    public async Task<AssignmentResponseDto> RestoreAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var assignment = await GetRequiredAssignmentAsync(id, cancellationToken);

        if (assignment.Restore(GetUtcNow()))
        {
            await assignmentRepository.SaveChangesAsync(cancellationToken);
        }

        return await GetRequiredResponseAsync(id, cancellationToken);
    }

    private async Task<Assignment> GetRequiredAssignmentAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var assignment = await assignmentRepository.GetByIdAsync(id, cancellationToken);

        return assignment ?? throw CreateNotFoundException(id);
    }

    private async Task<AssignmentResponseDto> GetRequiredResponseAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var response = await assignmentRepository.GetResponseByIdAsync(id, cancellationToken);

        return response ?? throw CreateNotFoundException(id);
    }

    private async Task EnsureTaskTypeExistsAsync(
        int taskTypeId,
        CancellationToken cancellationToken)
    {
        if (!await taskTypeRepository.ExistsAsync(taskTypeId, cancellationToken))
        {
            throw new BusinessValidationException(
                $"Task type with ID '{taskTypeId}' does not exist.");
        }
    }

    private DateTime GetUtcNow()
    {
        return timeProvider.GetUtcNow().UtcDateTime;
    }

    private static void EnsureStartDateIsNotPast(DateOnly startDate, DateTime utcNow)
    {
        if (startDate < IsraelBusinessDate.FromUtc(utcNow))
        {
            throw new BusinessValidationException(
                "Start date cannot be before today's date in Israel.");
        }
    }

    private static void ValidateDto<T>(T? dto)
        where T : class
    {
        if (dto is null)
        {
            throw new BusinessValidationException("Request data is required.");
        }

        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(dto);

        if (Validator.TryValidateObject(dto, validationContext, validationResults, validateAllProperties: true))
        {
            return;
        }

        var validationMessage = string.Join(
            " ",
            validationResults
                .Select(result => result.ErrorMessage)
                .Where(message => !string.IsNullOrWhiteSpace(message)));

        throw new BusinessValidationException(
            string.IsNullOrWhiteSpace(validationMessage)
                ? "Request data is invalid."
                : validationMessage);
    }

    private static NotFoundException CreateNotFoundException(int id)
    {
        return new NotFoundException($"Assignment with ID '{id}' was not found.");
    }
}
