using Assignments.Core.DTOs;

namespace Assignments.Core.Interfaces;

public interface IAssignmentService
{
    Task<IReadOnlyList<AssignmentResponseDto>> GetAllAsync(
        AssignmentFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<AssignmentResponseDto> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AssignmentResponseDto>> GetCompletedAsync(
        bool includeArchived = false,
        CancellationToken cancellationToken = default);

    Task<AssignmentResponseDto> CreateAsync(
        CreateAssignmentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<AssignmentResponseDto> UpdateAsync(
        int id,
        UpdateAssignmentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<AssignmentResponseDto> UpdateStatusAsync(
        int id,
        UpdateStatusRequestDto request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<AssignmentResponseDto> ArchiveAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<AssignmentResponseDto> RestoreAsync(
        int id,
        CancellationToken cancellationToken = default);
}
