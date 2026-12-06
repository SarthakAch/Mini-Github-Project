using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AssignmentWorkflow.Data.Migrations;

/// <summary>Creates the Notifications table populated by the background event worker.</summary>
[DbContext(typeof(AssignmentDbContext))]
[Migration("20261206000500_AddNotifications")]
public sealed class AddNotifications : Migration
{
    /// <summary>Creates the Notifications table with foreign keys to Users and Assignments.</summary>
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Notifications",
            columns: table => new
            {
                NotificationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RecipientUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Notifications", notification => notification.NotificationId);
                table.ForeignKey(
                    name: "FK_Notifications_Assignments_AssignmentId",
                    column: notification => notification.AssignmentId,
                    principalTable: "Assignments",
                    principalColumn: "AssignmentId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Notifications_Users_RecipientUserId",
                    column: notification => notification.RecipientUserId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_AssignmentId",
            table: "Notifications",
            column: "AssignmentId");

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_RecipientUserId",
            table: "Notifications",
            column: "RecipientUserId");
    }

    /// <summary>Removes the Notifications table when this migration is rolled back.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Notifications");
    }

    /// <summary>Describes the model after this migration.</summary>
    protected override void BuildTargetModel(Microsoft.EntityFrameworkCore.ModelBuilder modelBuilder)
    {
        NotificationsV5Model.Build(modelBuilder);
    }
}
