using Assignments.Core.DTOs;
using Assignments.Core.Interfaces;

namespace Assignments.Core.Services;

public sealed class TaskTypeService(ITaskTypeRepository taskTypeRepository) : ITaskTypeService
{
    public Task<IReadOnlyList<TaskTypeResponseDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return taskTypeRepository.GetAllAsync(cancellationToken);
    }
}
