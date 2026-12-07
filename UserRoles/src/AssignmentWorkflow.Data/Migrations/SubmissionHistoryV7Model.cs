using Microsoft.EntityFrameworkCore;

namespace AssignmentWorkflow.Data.Migrations;

// Frozen historical model for migration 7. Do not change this when adding future migrations.
internal static class SubmissionHistoryV7Model
{
    internal static void Build(ModelBuilder modelBuilder)
    {
        SubmissionsV6Model.Build(modelBuilder);

        modelBuilder.Entity("AssignmentWorkflow.Domain.SubmissionHistoryEntry", entity =>
        {
            entity.Property<Guid>("SubmissionHistoryEntryId").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            entity.Property<string>("Action").IsRequired().HasMaxLength(50).HasColumnType("nvarchar(50)");
            entity.Property<Guid>("AssignmentId").HasColumnType("uniqueidentifier");
            entity.Property<DateTimeOffset>("OccurredAtUtc").HasColumnType("datetimeoffset");
            entity.Property<Guid>("SubmissionId").HasColumnType("uniqueidentifier");
            entity.HasKey("SubmissionHistoryEntryId");
            entity.HasIndex("AssignmentId");
            entity.HasIndex("SubmissionId");
            entity.ToTable("SubmissionHistoryEntries");
            entity.HasOne("AssignmentWorkflow.Domain.Assignment", null)
                .WithMany()
                .HasForeignKey("AssignmentId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
            entity.HasOne("AssignmentWorkflow.Domain.Submission", null)
                .WithMany()
                .HasForeignKey("SubmissionId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });
    }
}
