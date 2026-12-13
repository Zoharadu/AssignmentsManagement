using Assignments.Core.DTOs;

namespace Assignments.Core.Interfaces;

public interface ITaskTypeRepository
{
    Task<IReadOnlyList<TaskTypeResponseDto>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        int id,
        CancellationToken cancellationToken = default);
}
