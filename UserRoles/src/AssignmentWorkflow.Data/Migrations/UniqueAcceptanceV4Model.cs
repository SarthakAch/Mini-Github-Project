using Microsoft.EntityFrameworkCore;

namespace AssignmentWorkflow.Data.Migrations;

// Frozen historical model for migration 4. Do not change this when adding future migrations.
internal static class UniqueAcceptanceV4Model
{
    internal static void Build(ModelBuilder modelBuilder)
    {
        StudentRepositoriesV3Model.Build(modelBuilder);

        modelBuilder.Entity("AssignmentWorkflow.Domain.StudentRepository", entity =>
        {
            entity.HasIndex("StudentId", "AssignmentId").IsUnique();
        });
    }
}
