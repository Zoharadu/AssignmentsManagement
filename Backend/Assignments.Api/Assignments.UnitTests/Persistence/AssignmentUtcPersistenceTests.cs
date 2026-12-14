using System.Text.Json;
using Assignments.Core.Entities;
using Assignments.Core.Exceptions;
using Assignments.Infrastructure.Persistence;
using Assignments.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Assignments.UnitTests.Persistence;

public sealed class AssignmentUtcPersistenceTests
{
    private static readonly DateTime CreatedAtUtc =
        new(2026, 12, 14, 8, 15, 30, DateTimeKind.Utc);

    [Fact]
    public void UtcConverters_CurrentModel_HasNoPendingSchemaChanges()
    {
        var databasePath = CreateDatabasePath();

        try
        {
            using var context = CreateDbContext(databasePath);

            Assert.False(context.Database.HasPendingModelChanges());
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task UtcValues_NewDbContext_PreserveClockValueAndUtcKind()
    {
        var databasePath = CreateDatabasePath();

        try
        {
            var completedAtUtc = CreatedAtUtc.AddDays(1).AddTicks(1234);
            var assignment = CreateAssignment();
            assignment.MarkCompleted(completedAtUtc);

            await SaveAssignmentAsync(databasePath, assignment);

            await using var readContext = CreateDbContext(databasePath);
            var loaded = await readContext.Assignments.AsNoTracking().SingleAsync();

            Assert.Equal(CreatedAtUtc.Ticks, loaded.CreatedAt.Ticks);
            Assert.Equal(DateTimeKind.Utc, loaded.CreatedAt.Kind);
            Assert.NotNull(loaded.EndDate);
            Assert.Equal(completedAtUtc.Ticks, loaded.EndDate.Value.Ticks);
            Assert.Equal(DateTimeKind.Utc, loaded.EndDate.Value.Kind);
            Assert.NotNull(loaded.UpdatedAt);
            Assert.Equal(completedAtUtc.Ticks, loaded.UpdatedAt.Value.Ticks);
            Assert.Equal(DateTimeKind.Utc, loaded.UpdatedAt.Value.Kind);
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task NullableUtcValues_NewDbContext_RemainNull()
    {
        var databasePath = CreateDatabasePath();

        try
        {
            await SaveAssignmentAsync(databasePath, CreateAssignment());

            await using var readContext = CreateDbContext(databasePath);
            var loaded = await readContext.Assignments.AsNoTracking().SingleAsync();

            Assert.Null(loaded.EndDate);
            Assert.Null(loaded.UpdatedAt);
            Assert.Equal(DateTimeKind.Utc, loaded.CreatedAt.Kind);
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task LoadedCompletedAssignment_ValidStartDateUpdate_Succeeds()
    {
        var databasePath = CreateDatabasePath();

        try
        {
            var completedAtUtc = CreatedAtUtc.AddDays(1);
            var assignment = CreateAssignment();
            assignment.MarkCompleted(completedAtUtc);
            await SaveAssignmentAsync(databasePath, assignment);

            await using (var updateContext = CreateDbContext(databasePath))
            {
                var loaded = await updateContext.Assignments.SingleAsync();

                var wasChanged = loaded.UpdateDetails(
                    loaded.Name,
                    new DateOnly(2026, 12, 15),
                    loaded.TaskTypeId,
                    loaded.Description,
                    loaded.IsRecurring,
                    completedAtUtc.AddHours(1));

                Assert.True(wasChanged);
                await updateContext.SaveChangesAsync();
            }

            await using var readContext = CreateDbContext(databasePath);
            var reloaded = await readContext.Assignments.AsNoTracking().SingleAsync();
            Assert.Equal(new DateOnly(2026, 12, 15), reloaded.StartDate);
            Assert.Equal(DateTimeKind.Utc, reloaded.EndDate!.Value.Kind);
            Assert.Equal(DateTimeKind.Utc, reloaded.UpdatedAt!.Value.Kind);
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task LoadedCompletedAssignment_StartAfterEndDate_ThrowsBusinessValidationException()
    {
        var databasePath = CreateDatabasePath();

        try
        {
            var completedAtUtc = CreatedAtUtc.AddDays(1);
            var assignment = CreateAssignment();
            assignment.MarkCompleted(completedAtUtc);
            await SaveAssignmentAsync(databasePath, assignment);

            await using var updateContext = CreateDbContext(databasePath);
            var loaded = await updateContext.Assignments.SingleAsync();

            var exception = Assert.Throws<BusinessValidationException>(() => loaded.UpdateDetails(
                loaded.Name,
                new DateOnly(2026, 12, 16),
                loaded.TaskTypeId,
                loaded.Description,
                loaded.IsRecurring,
                completedAtUtc.AddHours(1)));

            Assert.Contains("after its completion date", exception.Message);
            Assert.Equal(new DateOnly(2026, 12, 14), loaded.StartDate);
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task CompletionAndReopen_NewDbContexts_PreserveUtcAndClearEndDate()
    {
        var databasePath = CreateDatabasePath();

        try
        {
            await SaveAssignmentAsync(databasePath, CreateAssignment());
            var completedAtUtc = CreatedAtUtc.AddHours(3);
            var reopenedAtUtc = completedAtUtc.AddHours(1);

            await using (var completeContext = CreateDbContext(databasePath))
            {
                var loaded = await completeContext.Assignments.SingleAsync();
                loaded.MarkCompleted(completedAtUtc);
                await completeContext.SaveChangesAsync();
            }

            await using (var reopenContext = CreateDbContext(databasePath))
            {
                var loaded = await reopenContext.Assignments.SingleAsync();
                Assert.Equal(DateTimeKind.Utc, loaded.EndDate!.Value.Kind);
                loaded.MarkIncomplete(reopenedAtUtc);
                await reopenContext.SaveChangesAsync();
            }

            await using var readContext = CreateDbContext(databasePath);
            var reloaded = await readContext.Assignments.AsNoTracking().SingleAsync();
            Assert.False(reloaded.IsCompleted);
            Assert.Null(reloaded.EndDate);
            Assert.Equal(reopenedAtUtc.Ticks, reloaded.UpdatedAt!.Value.Ticks);
            Assert.Equal(DateTimeKind.Utc, reloaded.UpdatedAt.Value.Kind);
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task ArchiveEligibleAsync_EligibleAssignment_ArchivesAndRestoresUtcKinds()
    {
        var databasePath = CreateDatabasePath();

        try
        {
            var completedAtUtc = CreatedAtUtc.AddHours(1);
            var utcNow = completedAtUtc.AddDays(7).AddTicks(1);
            var assignment = CreateAssignment();
            assignment.MarkCompleted(completedAtUtc);
            await SaveAssignmentAsync(databasePath, assignment);

            await using (var archiveContext = CreateDbContext(databasePath))
            {
                var repository = new AssignmentRepository(archiveContext);
                var archivedCount = await repository.ArchiveEligibleAsync(utcNow);
                Assert.Equal(1, archivedCount);
            }

            await using var readContext = CreateDbContext(databasePath);
            var reloaded = await readContext.Assignments.AsNoTracking().SingleAsync();
            Assert.True(reloaded.IsArchived);
            Assert.True(reloaded.IsCompleted);
            Assert.Equal(completedAtUtc.Ticks, reloaded.EndDate!.Value.Ticks);
            Assert.Equal(DateTimeKind.Utc, reloaded.EndDate.Value.Kind);
            Assert.Equal(utcNow.Ticks, reloaded.UpdatedAt!.Value.Ticks);
            Assert.Equal(DateTimeKind.Utc, reloaded.UpdatedAt.Value.Kind);
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    [Fact]
    public async Task ResponseProjection_CompletedAssignment_SerializesEndDateWithUtcMarker()
    {
        var databasePath = CreateDatabasePath();

        try
        {
            var assignment = CreateAssignment();
            assignment.MarkCompleted(CreatedAtUtc.AddHours(2));
            await SaveAssignmentAsync(databasePath, assignment);

            await using var readContext = CreateDbContext(databasePath);
            var repository = new AssignmentRepository(readContext);
            var response = await repository.GetResponseByIdAsync(assignment.Id);
            var json = JsonSerializer.Serialize(response, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            using var document = JsonDocument.Parse(json);
            var endDate = document.RootElement.GetProperty("endDate").GetString();

            Assert.NotNull(response);
            Assert.Equal(DateTimeKind.Utc, response.EndDate!.Value.Kind);
            Assert.NotNull(endDate);
            Assert.EndsWith("Z", endDate, StringComparison.Ordinal);
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    private static Assignment CreateAssignment()
    {
        return new Assignment(
            "UTC persistence test",
            new DateOnly(2026, 12, 14),
            1,
            CreatedAtUtc,
            "Regression test",
            false);
    }

    private static async Task SaveAssignmentAsync(string databasePath, Assignment assignment)
    {
        await using var context = CreateDbContext(databasePath);
        await context.Database.MigrateAsync();
        context.Assignments.Add(assignment);
        await context.SaveChangesAsync();
    }

    private static AssignmentsDbContext CreateDbContext(string databasePath)
    {
        var options = new DbContextOptionsBuilder<AssignmentsDbContext>()
            .UseSqlite($"Data Source={databasePath}")
            .Options;

        return new AssignmentsDbContext(options);
    }

    private static string CreateDatabasePath()
    {
        return Path.Combine(
            Path.GetTempPath(),
            $"assignments-utc-regression-{Guid.NewGuid():N}.db");
    }

    private static void DeleteDatabase(string databasePath)
    {
        SqliteConnection.ClearAllPools();
        File.Delete(databasePath);
        File.Delete($"{databasePath}-shm");
        File.Delete($"{databasePath}-wal");
    }
}
