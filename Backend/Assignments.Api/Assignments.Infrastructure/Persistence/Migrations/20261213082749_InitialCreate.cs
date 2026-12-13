using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Assignments.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TaskTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskTypes", x => x.Id);
                    table.CheckConstraint("CK_TaskTypes_Name_MaxLength", "length(\"Name\") <= 100");
                    table.CheckConstraint("CK_TaskTypes_Name_NotEmpty", "length(trim(\"Name\", char(9) || char(10) || char(11) || char(12) || char(13) || ' ')) > 0");
                });

            migrationBuilder.CreateTable(
                name: "Assignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    EndDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    TaskTypeId = table.Column<int>(type: "INTEGER", nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    IsCompleted = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    IsRecurring = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    IsArchived = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    AutoArchiveSuppressed = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assignments", x => x.Id);
                    table.CheckConstraint("CK_Assignments_Completion_EndDate", "(\"IsCompleted\" = 1 AND \"EndDate\" IS NOT NULL) OR (\"IsCompleted\" = 0 AND \"EndDate\" IS NULL)");
                    table.CheckConstraint("CK_Assignments_Description_MaxLength", "\"Description\" IS NULL OR length(\"Description\") <= 2000");
                    table.CheckConstraint("CK_Assignments_Name_MaxLength", "length(\"Name\") <= 200");
                    table.CheckConstraint("CK_Assignments_Name_NotEmpty", "length(trim(\"Name\", char(9) || char(10) || char(11) || char(12) || char(13) || ' ')) > 0");
                    table.ForeignKey(
                        name: "FK_Assignments_TaskTypes_TaskTypeId",
                        column: x => x.TaskTypeId,
                        principalTable: "TaskTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "TaskTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Personal" },
                    { 2, "Work" },
                    { 3, "Study" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_IsArchived_IsCompleted_AutoArchiveSuppressed_EndDate",
                table: "Assignments",
                columns: new[] { "IsArchived", "IsCompleted", "AutoArchiveSuppressed", "EndDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_IsArchived_StartDate",
                table: "Assignments",
                columns: new[] { "IsArchived", "StartDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_TaskTypeId",
                table: "Assignments",
                column: "TaskTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskTypes_Name",
                table: "TaskTypes",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Assignments");

            migrationBuilder.DropTable(
                name: "TaskTypes");
        }
    }
}
