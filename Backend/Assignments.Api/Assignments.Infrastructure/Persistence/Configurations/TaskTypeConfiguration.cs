using Assignments.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Assignments.Infrastructure.Persistence.Configurations;

public sealed class TaskTypeConfiguration : IEntityTypeConfiguration<TaskType>
{
    public void Configure(EntityTypeBuilder<TaskType> builder)
    {
        builder.ToTable(
            "TaskTypes",
            tableBuilder =>
            {
                tableBuilder.HasCheckConstraint(
                    "CK_TaskTypes_Name_NotEmpty",
                    "length(trim(\"Name\", char(9) || char(10) || char(11) || " +
                    "char(12) || char(13) || ' ')) > 0");
                tableBuilder.HasCheckConstraint(
                    "CK_TaskTypes_Name_MaxLength",
                    $"length(\"Name\") <= {TaskType.MaxNameLength}");
            });

        builder.HasKey(taskType => taskType.Id);

        builder.Property(taskType => taskType.Name)
            .IsRequired()
            .HasMaxLength(TaskType.MaxNameLength);

        builder.HasIndex(taskType => taskType.Name)
            .IsUnique();

        builder.HasData(
            new { Id = 1, Name = "Personal" },
            new { Id = 2, Name = "Work" },
            new { Id = 3, Name = "Study" });
    }
}
