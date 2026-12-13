using Assignments.Api.Options;
using Assignments.Core.Entities;
using Assignments.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Assignments.Api.Data;

public sealed class DevelopmentDataSeeder(
    AssignmentsDbContext dbContext,
    TimeProvider timeProvider,
    IOptions<SeedDataSettings> seedDataOptions,
    ILogger<DevelopmentDataSeeder> logger)
{
    private static readonly string[] RequiredTaskTypeNames = ["Personal", "Work", "Study"];

    private readonly SeedDataSettings _settings = seedDataOptions.Value;

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (!_settings.Enabled)
        {
            logger.LogInformation("Development seed data is disabled by configuration.");
            return;
        }

        var definitions = CreateDefinitions();
        var taskTypeIds = await GetTaskTypeIdsAsync(cancellationToken);
        var seedNames = definitions.Select(definition => definition.Name).ToArray();
        var existingNames = await dbContext.Assignments
            .AsNoTracking()
            .Where(assignment => seedNames.Contains(assignment.Name))
            .Select(assignment => assignment.Name)
            .ToListAsync(cancellationToken);
        var existingNameSet = existingNames.ToHashSet(StringComparer.Ordinal);
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var assignmentsToAdd = definitions
            .Where(definition => !existingNameSet.Contains(definition.Name))
            .Select(definition => CreateAssignment(definition, taskTypeIds, utcNow))
            .ToArray();

        if (assignmentsToAdd.Length == 0)
        {
            logger.LogInformation("Development seed data is already present.");
            return;
        }

        dbContext.Assignments.AddRange(assignmentsToAdd);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Development seed data completed. AddedAssignments: {AddedAssignments}.",
            assignmentsToAdd.Length);
    }

    private async Task<IReadOnlyDictionary<string, int>> GetTaskTypeIdsAsync(
        CancellationToken cancellationToken)
    {
        var taskTypes = await dbContext.TaskTypes
            .AsNoTracking()
            .Where(taskType => RequiredTaskTypeNames.Contains(taskType.Name))
            .Select(taskType => new { taskType.Name, taskType.Id })
            .ToListAsync(cancellationToken);
        var taskTypeIds = taskTypes.ToDictionary(
            taskType => taskType.Name,
            taskType => taskType.Id,
            StringComparer.OrdinalIgnoreCase);
        var missingTaskTypes = RequiredTaskTypeNames
            .Where(taskTypeName => !taskTypeIds.ContainsKey(taskTypeName))
            .ToArray();

        if (missingTaskTypes.Length > 0)
        {
            throw new InvalidOperationException(
                $"Development seed data requires task types: {string.Join(", ", missingTaskTypes)}.");
        }

        return taskTypeIds;
    }

    private static Assignment CreateAssignment(
        AssignmentSeedDefinition definition,
        IReadOnlyDictionary<string, int> taskTypeIds,
        DateTime utcNow)
    {
        var assignment = new Assignment(
            definition.Name,
            DateOnly.FromDateTime(utcNow.AddDays(definition.StartDayOffset)),
            taskTypeIds[definition.TaskTypeName],
            utcNow.AddDays(-definition.CreatedDaysAgo),
            definition.Description,
            definition.IsRecurring);

        if (definition.CompletedDaysAgo is int completedDaysAgo)
        {
            assignment.MarkCompleted(utcNow.AddDays(-completedDaysAgo));
        }

        if (definition.ArchivedDaysAgo is int archivedDaysAgo)
        {
            assignment.Archive(utcNow.AddDays(-archivedDaysAgo));
        }

        if (definition.RestoredDaysAgo is int restoredDaysAgo)
        {
            assignment.Restore(utcNow.AddDays(-restoredDaysAgo));
        }

        return assignment;
    }

    private static AssignmentSeedDefinition[] CreateDefinitions()
    {
        return
        [
            new(
                "Demo - Schedule annual health check",
                "Personal",
                -2,
                10,
                "Book a routine checkup and prepare a list of questions.",
                false),
            new(
                "Demo - Plan weekly meals",
                "Personal",
                1,
                3,
                "Create a balanced meal plan and grocery list for the coming week.",
                true),
            new(
                "Demo - Complete weekend home cleaning",
                "Personal",
                -5,
                12,
                "Clean the kitchen, living room, and workspace.",
                true,
                CompletedDaysAgo: 2),
            new(
                "Demo - Renew library books",
                "Personal",
                -10,
                14,
                null,
                false,
                CompletedDaysAgo: 0),
            new(
                "Demo - Organize last year's tax documents",
                "Personal",
                -50,
                70,
                "Sort receipts and statements into labeled folders.",
                false,
                CompletedDaysAgo: 35,
                ArchivedDaysAgo: 25),
            new(
                "Demo - Donate unused clothes",
                "Personal",
                -30,
                45,
                null,
                false,
                ArchivedDaysAgo: 10),
            new(
                "Demo - Restore family photo backup",
                "Personal",
                -40,
                60,
                "Verify the restored archive and keep it available for reference.",
                false,
                CompletedDaysAgo: 20,
                ArchivedDaysAgo: 12,
                RestoredDaysAgo: 2),
            new(
                "Demo - Prepare project kickoff agenda",
                "Work",
                5,
                4,
                "Outline goals, responsibilities, milestones, and open questions.",
                false),
            new(
                "Demo - Review team priorities",
                "Work",
                -3,
                8,
                null,
                true),
            new(
                "Demo - Submit monthly expense report",
                "Work",
                -8,
                15,
                "Attach receipts and verify each expense category.",
                true,
                CompletedDaysAgo: 1),
            new(
                "Demo - Finalize sprint retrospective notes",
                "Work",
                -9,
                18,
                "Summarize action items and assign owners for follow-up.",
                true,
                CompletedDaysAgo: 7),
            new(
                "Demo - Publish quarterly performance report",
                "Work",
                -40,
                55,
                "Share the approved report with department stakeholders.",
                true,
                CompletedDaysAgo: 25,
                ArchivedDaysAgo: 15),
            new(
                "Demo - Retire obsolete documentation",
                "Work",
                -20,
                35,
                "Move outdated process documents to the archive.",
                false,
                ArchivedDaysAgo: 5),
            new(
                "Demo - Schedule stakeholder sync",
                "Work",
                14,
                2,
                "Coordinate a time and prepare a concise progress update.",
                true),
            new(
                "Demo - Read distributed systems chapter",
                "Study",
                3,
                5,
                "Read the chapter and summarize the main consistency models.",
                false),
            new(
                "Demo - Practice Spanish vocabulary",
                "Study",
                -1,
                9,
                null,
                true),
            new(
                "Demo - Complete database normalization exercises",
                "Study",
                -6,
                16,
                "Solve exercises covering first through third normal form.",
                false,
                CompletedDaysAgo: 3),
            new(
                "Demo - Watch cloud architecture lecture",
                "Study",
                -8,
                20,
                null,
                true,
                CompletedDaysAgo: 6),
            new(
                "Demo - Submit algorithms assignment",
                "Study",
                -55,
                75,
                "Review the final solution and submission receipt.",
                false,
                CompletedDaysAgo: 40,
                ArchivedDaysAgo: 25),
            new(
                "Demo - Archive last semester notes",
                "Study",
                -50,
                65,
                null,
                false,
                ArchivedDaysAgo: 20)
        ];
    }

    private sealed record AssignmentSeedDefinition(
        string Name,
        string TaskTypeName,
        int StartDayOffset,
        int CreatedDaysAgo,
        string? Description,
        bool IsRecurring,
        int? CompletedDaysAgo = null,
        int? ArchivedDaysAgo = null,
        int? RestoredDaysAgo = null);
}
