using Microsoft.EntityFrameworkCore;

namespace AssignmentWorkflow.Data.Migrations;

// Frozen historical model for migration 5. Do not change this when adding future migrations.
internal static class NotificationsV5Model
{
    internal static void Build(ModelBuilder modelBuilder)
    {
        UniqueAcceptanceV4Model.Build(modelBuilder);

        modelBuilder.Entity("AssignmentWorkflow.Domain.Notification", entity =>
        {
            entity.Property<Guid>("NotificationId").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            entity.Property<Guid>("AssignmentId").HasColumnType("uniqueidentifier");
            entity.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<string>("Message").IsRequired().HasMaxLength(500).HasColumnType("nvarchar(500)");
            entity.Property<Guid>("RecipientUserId").HasColumnType("uniqueidentifier");
            entity.HasKey("NotificationId");
            entity.HasIndex("AssignmentId");
            entity.HasIndex("RecipientUserId");
            entity.ToTable("Notifications");
            entity.HasOne("AssignmentWorkflow.Domain.Assignment", null)
                .WithMany()
                .HasForeignKey("AssignmentId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
            entity.HasOne("AssignmentWorkflow.Domain.User", null)
                .WithMany()
                .HasForeignKey("RecipientUserId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });
    }
}
