using Microsoft.EntityFrameworkCore;

namespace AssignmentWorkflow.Data.Migrations;

// Frozen historical model for migration 3. Do not change this when adding future migrations.
internal static class StudentRepositoriesV3Model
{
    internal static void Build(ModelBuilder modelBuilder)
    {
        AssignmentsV2Model.Build(modelBuilder);

        modelBuilder.Entity("AssignmentWorkflow.Domain.StudentRepository", entity =>
        {
            entity.Property<Guid>("StudentRepositoryId").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            entity.Property<DateTimeOffset>("AcceptedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<Guid>("AssignmentId").HasColumnType("uniqueidentifier");
            entity.Property<string>("RepositoryName").IsRequired().HasMaxLength(200).HasColumnType("nvarchar(200)");
            entity.Property<Guid>("StudentId").HasColumnType("uniqueidentifier");
            entity.HasKey("StudentRepositoryId");
            entity.HasIndex("AssignmentId");
            entity.HasIndex("StudentId");
            entity.ToTable("StudentRepositories");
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
