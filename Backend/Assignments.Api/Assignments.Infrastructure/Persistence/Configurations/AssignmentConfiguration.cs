using Assignments.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Assignments.Infrastructure.Persistence.Configurations;

public sealed class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    private static readonly ValueConverter<DateTime, DateTime> UtcDateTimeConverter = new(
        value => value,
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static readonly ValueConverter<DateTime?, DateTime?> NullableUtcDateTimeConverter = new(
        value => value,
        value => value.HasValue
            ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
            : null);

    public void Configure(EntityTypeBuilder<Assignment> builder)
    {
        builder.ToTable(
            "Assignments",
            tableBuilder =>
            {
                tableBuilder.HasCheckConstraint(
                    "CK_Assignments_Name_NotEmpty",
                    "length(trim(\"Name\", char(9) || char(10) || char(11) || " +
                    "char(12) || char(13) || ' ')) > 0");
                tableBuilder.HasCheckConstraint(
                    "CK_Assignments_Name_MaxLength",
                    $"length(\"Name\") <= {Assignment.MaxNameLength}");
                tableBuilder.HasCheckConstraint(
                    "CK_Assignments_Description_MaxLength",
                    $"\"Description\" IS NULL OR length(\"Description\") <= {Assignment.MaxDescriptionLength}");
                tableBuilder.HasCheckConstraint(
                    "CK_Assignments_Completion_EndDate",
                    "(\"IsCompleted\" = 1 AND \"EndDate\" IS NOT NULL) OR " +
                    "(\"IsCompleted\" = 0 AND \"EndDate\" IS NULL)");
            });

        builder.HasKey(assignment => assignment.Id);

        builder.Property(assignment => assignment.Name)
            .IsRequired()
            .HasMaxLength(Assignment.MaxNameLength);

        builder.Property(assignment => assignment.StartDate)
            .IsRequired();

        builder.Property(assignment => assignment.EndDate)
            .HasConversion(NullableUtcDateTimeConverter);

        builder.Property(assignment => assignment.Description)
            .HasMaxLength(Assignment.MaxDescriptionLength);

        builder.Property(assignment => assignment.TaskTypeId)
            .IsRequired();

        builder.Property(assignment => assignment.IsCompleted)
            .HasDefaultValue(false);

        builder.Property(assignment => assignment.IsRecurring)
            .HasDefaultValue(false);

        builder.Property(assignment => assignment.IsArchived)
            .HasDefaultValue(false);

        builder.Property(assignment => assignment.AutoArchiveSuppressed)
            .HasDefaultValue(false);

        builder.Property(assignment => assignment.CreatedAt)
            .HasConversion(UtcDateTimeConverter)
            .IsRequired();

        builder.Property(assignment => assignment.UpdatedAt)
            .HasConversion(NullableUtcDateTimeConverter);

        builder.HasOne(assignment => assignment.TaskType)
            .WithMany(taskType => taskType.Assignments)
            .HasForeignKey(assignment => assignment.TaskTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(assignment => new { assignment.IsArchived, assignment.StartDate });

        builder.HasIndex(assignment => new
        {
            assignment.IsArchived,
            assignment.IsCompleted,
            assignment.AutoArchiveSuppressed,
            assignment.EndDate
        });

        builder.HasIndex(assignment => assignment.TaskTypeId);
    }
}
