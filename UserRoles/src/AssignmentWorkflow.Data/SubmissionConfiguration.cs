using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssignmentWorkflow.Data;

/// <summary>Maps submissions with URL limits, immutable timestamps, status constraint, and foreign keys.</summary>
public sealed class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
    /// <summary>Configures primary key, column lengths, immutability, check constraint, and relationships.</summary>
    public void Configure(EntityTypeBuilder<Submission> builder)
    {
        builder.ToTable("Submissions", table => table.HasCheckConstraint(
            "CK_Submissions_Status",
            $"[Status] IN ({(int)SubmissionReviewStatus.Pending}, {(int)SubmissionReviewStatus.Reviewed})"));

        builder.HasKey(submission => submission.SubmissionId);
        builder.Property(submission => submission.SubmissionId).ValueGeneratedNever();
        builder.Property(submission => submission.StudentId).IsRequired();
        builder.Property(submission => submission.AssignmentId).IsRequired();
        builder.Property(submission => submission.RepositoryUrl)
            .HasMaxLength(Submission.MaximumRepositoryUrlLength)
            .IsRequired();

        var submittedAtProperty = builder.Property(submission => submission.SubmittedAtUtc).IsRequired();
        submittedAtProperty.Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);

        builder.Property(submission => submission.IsLate).IsRequired();
        builder.Property(submission => submission.Status).HasConversion<int>().IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(submission => submission.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Assignment>()
            .WithMany()
            .HasForeignKey(submission => submission.AssignmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(submission => submission.StudentId);
        builder.HasIndex(submission => submission.AssignmentId);
        builder.HasIndex(submission => new { submission.StudentId, submission.AssignmentId });
    }
}
