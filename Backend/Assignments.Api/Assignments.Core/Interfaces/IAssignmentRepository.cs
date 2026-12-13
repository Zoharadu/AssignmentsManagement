using Assignments.Core.DTOs;
using Assignments.Core.Entities;

namespace Assignments.Core.Interfaces;

public interface IAssignmentRepository
{
    Task<IReadOnlyList<AssignmentResponseDto>> GetAllAsync(
        AssignmentFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<Assignment?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<AssignmentResponseDto?> GetResponseByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Assignment assignment,
        CancellationToken cancellationToken = default);

    void Delete(Assignment assignment);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<int> ArchiveEligibleAsync(
        DateTime utcNow,
        CancellationToken cancellationToken = default);
}
