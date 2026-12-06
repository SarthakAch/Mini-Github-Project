using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AssignmentWorkflow.Data.Migrations;

/// <summary>Creates the StudentRepositories table linking students and accepted assignments.</summary>
[DbContext(typeof(AssignmentDbContext))]
[Migration("20261206000300_AddStudentRepositories")]
public sealed class AddStudentRepositories : Migration
{
    /// <summary>Creates StudentRepositories with foreign keys to Users and Assignments.</summary>
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "StudentRepositories",
            columns: table => new
            {
                StudentRepositoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RepositoryName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                AcceptedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudentRepositories", record => record.StudentRepositoryId);
                table.ForeignKey(
                    name: "FK_StudentRepositories_Assignments_AssignmentId",
                    column: record => record.AssignmentId,
                    principalTable: "Assignments",
                    principalColumn: "AssignmentId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_StudentRepositories_Users_StudentId",
                    column: record => record.StudentId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StudentRepositories_AssignmentId",
            table: "StudentRepositories",
            column: "AssignmentId");

        migrationBuilder.CreateIndex(
            name: "IX_StudentRepositories_StudentId",
            table: "StudentRepositories",
            column: "StudentId");
    }

    /// <summary>Removes StudentRepositories when this migration is rolled back.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "StudentRepositories");
    }

    /// <summary>Describes the model after this migration.</summary>
    protected override void BuildTargetModel(Microsoft.EntityFrameworkCore.ModelBuilder modelBuilder)
    {
        StudentRepositoriesV3Model.Build(modelBuilder);
    }
}
