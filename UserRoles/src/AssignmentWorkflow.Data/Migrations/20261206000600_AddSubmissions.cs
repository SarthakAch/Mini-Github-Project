using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AssignmentWorkflow.Data.Migrations;

/// <summary>Creates the Submissions table supporting multiple timestamped submissions per assignment.</summary>
[DbContext(typeof(AssignmentDbContext))]
[Migration("20261206000600_AddSubmissions")]
public sealed class AddSubmissions : Migration
{
    /// <summary>Creates the Submissions table with status check constraint, foreign keys, and indexes.</summary>
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Submissions",
            columns: table => new
            {
                SubmissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RepositoryUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                SubmittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                IsLate = table.Column<bool>(type: "bit", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Submissions", submission => submission.SubmissionId);
                table.CheckConstraint("CK_Submissions_Status", "[Status] IN (1, 2)");
                table.ForeignKey(
                    name: "FK_Submissions_Assignments_AssignmentId",
                    column: submission => submission.AssignmentId,
                    principalTable: "Assignments",
                    principalColumn: "AssignmentId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Submissions_Users_StudentId",
                    column: submission => submission.StudentId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Submissions_AssignmentId",
            table: "Submissions",
            column: "AssignmentId");

        migrationBuilder.CreateIndex(
            name: "IX_Submissions_StudentId",
            table: "Submissions",
            column: "StudentId");

        migrationBuilder.CreateIndex(
            name: "IX_Submissions_StudentId_AssignmentId",
            table: "Submissions",
            columns: ["StudentId", "AssignmentId"]);
    }

    /// <summary>Removes the Submissions table when this migration is rolled back.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Submissions");
    }

    /// <summary>Describes the model after this migration.</summary>
    protected override void BuildTargetModel(Microsoft.EntityFrameworkCore.ModelBuilder modelBuilder)
    {
        SubmissionsV6Model.Build(modelBuilder);
    }
}
