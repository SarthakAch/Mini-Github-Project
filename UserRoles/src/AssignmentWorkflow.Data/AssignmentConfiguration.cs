using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssignmentWorkflow.Data;

/// <summary>Maps assignments to SQL Server with key, length, and instructor foreign-key constraints.</summary>
public sealed class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    /// <summary>Configures table mapping, column lengths, and relationships.</summary>
    public void Configure(EntityTypeBuilder<Assignment> builder)
    {
        builder.ToTable("Assignments");
        builder.HasKey(assignment => assignment.AssignmentId);
        builder.Property(assignment => assignment.AssignmentId).ValueGeneratedNever();
        builder.Property(assignment => assignment.InstructorId).IsRequired();
        builder.Property(assignment => assignment.Name)
            .HasMaxLength(Assignment.MaximumNameLength)
            .IsRequired();
        builder.Property(assignment => assignment.Description)
            .HasMaxLength(Assignment.MaximumDescriptionLength)
            .IsRequired();
        builder.Property(assignment => assignment.DueDate).IsRequired();
        builder.Property(assignment => assignment.CreatedAtUtc).IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(assignment => assignment.InstructorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(assignment => assignment.InstructorId);
    }
}
