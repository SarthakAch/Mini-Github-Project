using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssignmentWorkflow.Data;

/// <summary>Maps notifications to SQL Server with foreign keys to Users and Assignments.</summary>
public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    /// <summary>Configures primary key, column lengths, foreign keys, and indexes.</summary>
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.HasKey(notification => notification.NotificationId);
        builder.Property(notification => notification.NotificationId).ValueGeneratedNever();
        builder.Property(notification => notification.RecipientUserId).IsRequired();
        builder.Property(notification => notification.AssignmentId).IsRequired();
        builder.Property(notification => notification.Message)
            .HasMaxLength(Notification.MaximumMessageLength)
            .IsRequired();
        builder.Property(notification => notification.CreatedAtUtc).IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(notification => notification.RecipientUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Assignment>()
            .WithMany()
            .HasForeignKey(notification => notification.AssignmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(notification => notification.RecipientUserId);
        builder.HasIndex(notification => notification.AssignmentId);
    }
}
