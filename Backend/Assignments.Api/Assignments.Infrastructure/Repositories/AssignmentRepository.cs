using System.Linq.Expressions;
using Assignments.Core.DTOs;
using Assignments.Core.Entities;
using Assignments.Core.Interfaces;
using Assignments.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Assignments.Infrastructure.Repositories;

public sealed class AssignmentRepository(AssignmentsDbContext dbContext) : IAssignmentRepository
{
    private static readonly Expression<Func<Assignment, AssignmentResponseDto>> ResponseProjection =
        assignment => new AssignmentResponseDto
        {
            Id = assignment.Id,
            Name = assignment.Name,
            StartDate = assignment.StartDate,
            EndDate = assignment.EndDate,
            TaskTypeId = assignment.TaskTypeId,
            TaskTypeName = assignment.TaskType.Name,
            Description = assignment.Description,
            IsCompleted = assignment.IsCompleted,
            IsRecurring = assignment.IsRecurring,
            IsArchived = assignment.IsArchived
        };

    public async Task<IReadOnlyList<AssignmentResponseDto>> GetAllAsync(
        AssignmentFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var query = dbContext.Assignments.AsNoTracking();

        if (!filter.IncludeArchived)
        {
            query = query.Where(assignment => !assignment.IsArchived);
        }

        if (filter.TaskTypeId.HasValue)
        {
            query = query.Where(assignment => assignment.TaskTypeId == filter.TaskTypeId.Value);
        }

        if (filter.IsCompleted.HasValue)
        {
            query = query.Where(assignment => assignment.IsCompleted == filter.IsCompleted.Value);
        }

        return await query
            .OrderByDescending(assignment => assignment.StartDate)
            .ThenByDescending(assignment => assignment.Id)
            .Select(ResponseProjection)
            .ToListAsync(cancellationToken);
    }

    public Task<Assignment?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Assignments.SingleOrDefaultAsync(
            assignment => assignment.Id == id,
            cancellationToken);
    }

    public Task<AssignmentResponseDto?> GetResponseByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Assignments
            .AsNoTracking()
            .Where(assignment => assignment.Id == id)
            .Select(ResponseProjection)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task AddAsync(
        Assignment assignment,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        await dbContext.Assignments.AddAsync(assignment, cancellationToken);
    }

    public void Delete(Assignment assignment)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        dbContext.Assignments.Remove(assignment);
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<int> ArchiveEligibleAsync(
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be in UTC.", nameof(utcNow));
        }

        var cutoffUtc = utcNow.AddDays(-7);

        return dbContext.Assignments
            .Where(assignment =>
                assignment.IsCompleted &&
                !assignment.IsArchived &&
                !assignment.AutoArchiveSuppressed &&
                assignment.EndDate.HasValue &&
                assignment.EndDate.Value < cutoffUtc)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(assignment => assignment.IsArchived, true)
                    .SetProperty(assignment => assignment.UpdatedAt, utcNow),
                cancellationToken);
    }
}
