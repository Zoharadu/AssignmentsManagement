using Assignments.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Assignments.Infrastructure.Persistence;

public sealed class AssignmentsDbContext(DbContextOptions<AssignmentsDbContext> options)
    : DbContext(options)
{
    public DbSet<Assignment> Assignments => Set<Assignment>();

    public DbSet<TaskType> TaskTypes => Set<TaskType>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AssignmentsDbContext).Assembly);
    }
}
