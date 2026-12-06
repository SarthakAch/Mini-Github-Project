using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AssignmentWorkflow.Data.Migrations;

/// <summary>Creates the assignments table linked to instructor users.</summary>
[DbContext(typeof(AssignmentDbContext))]
[Migration("20261206000200_AddAssignments")]
public sealed class AddAssignments : Migration
{
    /// <summary>Creates the Assignments table with foreign-key reference to Users.</summary>
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Assignments",
            columns: table => new
            {
                AssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                InstructorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Assignments", assignment => assignment.AssignmentId);
                table.ForeignKey(
                    name: "FK_Assignments_Users_InstructorId",
                    column: assignment => assignment.InstructorId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Assignments_InstructorId",
            table: "Assignments",
            column: "InstructorId");
    }

    /// <summary>Removes the Assignments table when this migration is rolled back.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Assignments");
    }

    /// <summary>Describes the model after this migration.</summary>
    protected override void BuildTargetModel(Microsoft.EntityFrameworkCore.ModelBuilder modelBuilder)
    {
        AssignmentsV2Model.Build(modelBuilder);
    }
}
