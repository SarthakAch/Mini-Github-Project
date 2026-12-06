using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AssignmentWorkflow.Data.Migrations;

/// <summary>Creates the initial users table for a new database.</summary>
[DbContext(typeof(AssignmentDbContext))]
[Migration("20261206000100_InitialUsers")]
public sealed class InitialUsers : Migration
{
    /// <summary>Creates users with a required and constrained role.</summary>
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Role = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", user => user.UserId);
                table.CheckConstraint("CK_Users_Role", "[Role] IN (1, 2)");
            });
    }

    /// <summary>Removes the users table when this migration is rolled back.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Users");
    }

    /// <summary>Describes the model after this migration.</summary>
    protected override void BuildTargetModel(Microsoft.EntityFrameworkCore.ModelBuilder modelBuilder)
    {
        UserRolesV1Model.Build(modelBuilder);
    }
}
