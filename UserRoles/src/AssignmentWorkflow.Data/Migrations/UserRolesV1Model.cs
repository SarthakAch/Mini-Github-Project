using Microsoft.EntityFrameworkCore;

namespace AssignmentWorkflow.Data.Migrations;

// Frozen historical model. Do not change this when adding future migrations.
internal static class UserRolesV1Model
{
    internal static void Build(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "10.0.0")
            .HasAnnotation("Relational:MaxIdentifierLength", 128);
        SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);
        modelBuilder.Entity("AssignmentWorkflow.Domain.User", entity =>
        {
            entity.Property<Guid>("UserId").ValueGeneratedNever().HasColumnType("uniqueidentifier");
            entity.Property<string>("Name").IsRequired().HasMaxLength(100).HasColumnType("nvarchar(100)");
            entity.Property<int>("Role").HasColumnType("int");
            entity.HasKey("UserId");
            entity.ToTable("Users", table => table.HasCheckConstraint("CK_Users_Role", "[Role] IN (1, 2)"));
        });
    }
}
