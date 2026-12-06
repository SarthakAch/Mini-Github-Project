using Microsoft.EntityFrameworkCore;

namespace AssignmentWorkflow.Data.Migrations;

// Frozen historical model for migration 2. Do not change this when adding future migrations.
internal static class AssignmentsV2Model
{
    internal static void Build(ModelBuilder modelBuilder)
    {
        UserRolesV1Model.Build(modelBuilder);

        modelBuilder.Entity("AssignmentWorkflow.Domain.Assignment", entity =>
        {
            entity.Property<Guid>("AssignmentId").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            entity.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<string>("Description").IsRequired().HasMaxLength(2000).HasColumnType("nvarchar(2000)");
            entity.Property<DateOnly>("DueDate").HasColumnType("date");
            entity.Property<Guid>("InstructorId").HasColumnType("uniqueidentifier");
            entity.Property<string>("Name").IsRequired().HasMaxLength(200).HasColumnType("nvarchar(200)");
            entity.HasKey("AssignmentId");
            entity.HasIndex("InstructorId");
            entity.ToTable("Assignments");
            entity.HasOne("AssignmentWorkflow.Domain.User", null)
                .WithMany()
                .HasForeignKey("InstructorId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });
    }
}
