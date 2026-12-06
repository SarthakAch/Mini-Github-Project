using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssignmentWorkflow.Data;

/// <summary>Maps student repository records with foreign keys to Users and Assignments.</summary>
public sealed class StudentRepositoryConfiguration : IEntityTypeConfiguration<StudentRepository>
{
    /// <summary>Configures keys, lengths, indexes, and relationships.</summary>
    public void Configure(EntityTypeBuilder<StudentRepository> builder)
    {
        builder.ToTable("StudentRepositories");
        builder.HasKey(record => record.StudentRepositoryId);
        builder.Property(record => record.StudentRepositoryId).ValueGeneratedNever();
        builder.Property(record => record.StudentId).IsRequired();
        builder.Property(record => record.AssignmentId).IsRequired();
        builder.Property(record => record.RepositoryName)
            .HasMaxLength(StudentRepository.MaximumRepositoryNameLength)
            .IsRequired();
        builder.Property(record => record.AcceptedAtUtc).IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(record => record.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Assignment>()
            .WithMany()
            .HasForeignKey(record => record.AssignmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(record => record.StudentId);
        builder.HasIndex(record => record.AssignmentId);
        builder.HasIndex(record => new { record.StudentId, record.AssignmentId }).IsUnique();
    }
}
