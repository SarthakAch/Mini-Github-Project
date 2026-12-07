using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AssignmentWorkflow.Data.Migrations;

/// <summary>Creates the SubmissionHistoryEntries table for chronological submission audit logs.</summary>
[DbContext(typeof(AssignmentDbContext))]
[Migration("20261206000700_AddSubmissionHistory")]
public sealed class AddSubmissionHistory : Migration
{
    /// <summary>Creates SubmissionHistoryEntries with foreign keys to Submissions and Assignments.</summary>
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SubmissionHistoryEntries",
            columns: table => new
            {
                SubmissionHistoryEntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SubmissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Action = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SubmissionHistoryEntries", entry => entry.SubmissionHistoryEntryId);
                table.ForeignKey(
                    name: "FK_SubmissionHistoryEntries_Assignments_AssignmentId",
                    column: entry => entry.AssignmentId,
                    principalTable: "Assignments",
                    principalColumn: "AssignmentId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_SubmissionHistoryEntries_Submissions_SubmissionId",
                    column: entry => entry.SubmissionId,
                    principalTable: "Submissions",
                    principalColumn: "SubmissionId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_SubmissionHistoryEntries_AssignmentId",
            table: "SubmissionHistoryEntries",
            column: "AssignmentId");

        migrationBuilder.CreateIndex(
            name: "IX_SubmissionHistoryEntries_SubmissionId",
            table: "SubmissionHistoryEntries",
            column: "SubmissionId");
    }

    /// <summary>Removes SubmissionHistoryEntries when this migration is rolled back.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "SubmissionHistoryEntries");
    }

    /// <summary>Describes the model after this migration.</summary>
    protected override void BuildTargetModel(Microsoft.EntityFrameworkCore.ModelBuilder modelBuilder)
    {
        SubmissionHistoryV7Model.Build(modelBuilder);
    }
}
