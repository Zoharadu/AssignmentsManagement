
using System;
using Assignments.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

#nullable disable

namespace Assignments.Infrastructure.Persistence.Migrations
{
    [DbContext(typeof(AssignmentsDbContext))]
    [Migration("20261213082749_InitialCreate")]
    partial class InitialCreate
    {
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder.HasAnnotation("ProductVersion", "10.0.12");

            modelBuilder.Entity("Assignments.Core.Entities.Assignment", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("INTEGER");

                    b.Property<bool>("AutoArchiveSuppressed")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("INTEGER")
                        .HasDefaultValue(false);

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("TEXT");

                    b.Property<string>("Description")
                        .HasMaxLength(2000)
                        .HasColumnType("TEXT");

                    b.Property<DateTime?>("EndDate")
                        .HasColumnType("TEXT");

                    b.Property<bool>("IsArchived")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("INTEGER")
                        .HasDefaultValue(false);

                    b.Property<bool>("IsCompleted")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("INTEGER")
                        .HasDefaultValue(false);

                    b.Property<bool>("IsRecurring")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("INTEGER")
                        .HasDefaultValue(false);

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("TEXT");

                    b.Property<DateOnly>("StartDate")
                        .HasColumnType("TEXT");

                    b.Property<int>("TaskTypeId")
                        .HasColumnType("INTEGER");

                    b.Property<DateTime?>("UpdatedAt")
                        .HasColumnType("TEXT");

                    b.HasKey("Id");

                    b.HasIndex("TaskTypeId");

                    b.HasIndex("IsArchived", "StartDate");

                    b.HasIndex("IsArchived", "IsCompleted", "AutoArchiveSuppressed", "EndDate");

                    b.ToTable("Assignments", null, t =>
                        {
                            t.HasCheckConstraint("CK_Assignments_Completion_EndDate", "(\"IsCompleted\" = 1 AND \"EndDate\" IS NOT NULL) OR (\"IsCompleted\" = 0 AND \"EndDate\" IS NULL)");

                            t.HasCheckConstraint("CK_Assignments_Description_MaxLength", "\"Description\" IS NULL OR length(\"Description\") <= 2000");

                            t.HasCheckConstraint("CK_Assignments_Name_MaxLength", "length(\"Name\") <= 200");

                            t.HasCheckConstraint("CK_Assignments_Name_NotEmpty", "length(trim(\"Name\", char(9) || char(10) || char(11) || char(12) || char(13) || ' ')) > 0");
                        });
                });

            modelBuilder.Entity("Assignments.Core.Entities.TaskType", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("INTEGER");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("TEXT");

                    b.HasKey("Id");

                    b.HasIndex("Name")
                        .IsUnique();

                    b.ToTable("TaskTypes", null, t =>
                        {
                            t.HasCheckConstraint("CK_TaskTypes_Name_MaxLength", "length(\"Name\") <= 100");

                            t.HasCheckConstraint("CK_TaskTypes_Name_NotEmpty", "length(trim(\"Name\", char(9) || char(10) || char(11) || char(12) || char(13) || ' ')) > 0");
                        });

                    b.HasData(
                        new
                        {
                            Id = 1,
                            Name = "Personal"
                        },
                        new
                        {
                            Id = 2,
                            Name = "Work"
                        },
                        new
                        {
                            Id = 3,
                            Name = "Study"
                        });
                });

            modelBuilder.Entity("Assignments.Core.Entities.Assignment", b =>
                {
                    b.HasOne("Assignments.Core.Entities.TaskType", "TaskType")
                        .WithMany("Assignments")
                        .HasForeignKey("TaskTypeId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("TaskType");
                });

            modelBuilder.Entity("Assignments.Core.Entities.TaskType", b =>
                {
                    b.Navigation("Assignments");
                });
#pragma warning restore 612, 618
        }
    }
}
