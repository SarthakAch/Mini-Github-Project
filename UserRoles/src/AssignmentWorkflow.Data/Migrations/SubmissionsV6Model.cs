using Microsoft.EntityFrameworkCore;

namespace AssignmentWorkflow.Data.Migrations;

// Frozen historical model for migration 6. Do not change this when adding future migrations.
internal static class SubmissionsV6Model
{
    internal static void Build(ModelBuilder modelBuilder)
    {
        NotificationsV5Model.Build(modelBuilder);

        modelBuilder.Entity("AssignmentWorkflow.Domain.Submission", entity =>
        {
            entity.Property<Guid>("SubmissionId").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            entity.Property<Guid>("AssignmentId").HasColumnType("uniqueidentifier");
            entity.Property<bool>("IsLate").HasColumnType("bit");
            entity.Property<string>("RepositoryUrl").IsRequired().HasMaxLength(500).HasColumnType("nvarchar(500)");
            entity.Property<int>("Status").HasColumnType("int");
            entity.Property<Guid>("StudentId").HasColumnType("uniqueidentifier");
            entity.Property<DateTimeOffset>("SubmittedAtUtc").HasColumnType("datetimeoffset");
            entity.HasKey("SubmissionId");
            entity.HasIndex("AssignmentId");
            entity.HasIndex("StudentId");
            entity.HasIndex("StudentId", "AssignmentId");
            entity.ToTable("Submissions", table => table.HasCheckConstraint(
                "CK_Submissions_Status", "[Status] IN (1, 2)"));
            entity.HasOne("AssignmentWorkflow.Domain.Assignment", null)
                .WithMany()
                .HasForeignKey("AssignmentId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
            entity.HasOne("AssignmentWorkflow.Domain.User", null)
                .WithMany()
                .HasForeignKey("StudentId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });
    }
}
