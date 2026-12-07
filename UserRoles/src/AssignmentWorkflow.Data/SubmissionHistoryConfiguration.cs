using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssignmentWorkflow.Data;

/// <summary>Maps chronological submission history entries to SQL Server.</summary>
public sealed class SubmissionHistoryConfiguration : IEntityTypeConfiguration<SubmissionHistoryEntry>
{
    /// <summary>Configures primary key, action length, foreign keys, and indexes.</summary>
    public void Configure(EntityTypeBuilder<SubmissionHistoryEntry> builder)
    {
        builder.ToTable("SubmissionHistoryEntries");
        builder.HasKey(entry => entry.SubmissionHistoryEntryId);
        builder.Property(entry => entry.SubmissionHistoryEntryId).ValueGeneratedNever();
        builder.Property(entry => entry.SubmissionId).IsRequired();
        builder.Property(entry => entry.AssignmentId).IsRequired();
        builder.Property(entry => entry.Action)
            .HasMaxLength(SubmissionHistoryEntry.MaximumActionLength)
            .IsRequired();
        builder.Property(entry => entry.OccurredAtUtc).IsRequired();

        builder.HasOne<Submission>()
            .WithMany()
            .HasForeignKey(entry => entry.SubmissionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Assignment>()
            .WithMany()
            .HasForeignKey(entry => entry.AssignmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(entry => entry.SubmissionId);
        builder.HasIndex(entry => entry.AssignmentId);
    }
}
