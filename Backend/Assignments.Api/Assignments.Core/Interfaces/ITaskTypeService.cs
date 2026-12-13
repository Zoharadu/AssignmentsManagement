using Assignments.Core.DTOs;

namespace Assignments.Core.Interfaces;

public interface ITaskTypeService
{
    Task<IReadOnlyList<TaskTypeResponseDto>> GetAllAsync(
        CancellationToken cancellationToken = default);
}
