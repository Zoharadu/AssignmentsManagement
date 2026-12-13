using Assignments.Core.DTOs;
using Assignments.Core.Interfaces;
using Assignments.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Assignments.Infrastructure.Repositories;

public sealed class TaskTypeRepository(AssignmentsDbContext dbContext) : ITaskTypeRepository
{
    public async Task<IReadOnlyList<TaskTypeResponseDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TaskTypes
            .AsNoTracking()
            .OrderBy(taskType => taskType.Id)
            .Select(taskType => new TaskTypeResponseDto
            {
                Id = taskType.Id,
                Name = taskType.Name
            })
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return dbContext.TaskTypes
            .AsNoTracking()
            .AnyAsync(taskType => taskType.Id == id, cancellationToken);
    }
}
