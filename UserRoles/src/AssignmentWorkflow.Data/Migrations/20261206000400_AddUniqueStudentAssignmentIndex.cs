using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AssignmentWorkflow.Data.Migrations;

/// <summary>Enforces a unique (StudentId, AssignmentId) index to prevent duplicate acceptances.</summary>
[DbContext(typeof(AssignmentDbContext))]
[Migration("20261206000400_AddUniqueStudentAssignmentIndex")]
public sealed class AddUniqueStudentAssignmentIndex : Migration
{
    /// <summary>Creates a unique composite index on StudentRepositories(StudentId, AssignmentId).</summary>
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_StudentRepositories_StudentId_AssignmentId",
            table: "StudentRepositories",
            columns: ["StudentId", "AssignmentId"],
            unique: true);
    }

    /// <summary>Removes the unique composite index when rolled back.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_StudentRepositories_StudentId_AssignmentId",
            table: "StudentRepositories");
    }

    /// <summary>Describes the model after this migration.</summary>
    protected override void BuildTargetModel(Microsoft.EntityFrameworkCore.ModelBuilder modelBuilder)
    {
        UniqueAcceptanceV4Model.Build(modelBuilder);
    }
}
