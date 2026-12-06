using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssignmentWorkflow.Data;

/// <summary>Maps users and enforces the supported role values in SQL Server.</summary>
public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    /// <summary>Configures keys, lengths and role storage.</summary>
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", table => table.HasCheckConstraint(
            "CK_Users_Role", $"[Role] IN ({(int)UserRole.Instructor}, {(int)UserRole.Student})"));
        builder.HasKey(user => user.UserId);
        builder.Property(user => user.UserId).ValueGeneratedNever();
        builder.Property(user => user.Name).HasMaxLength(User.MaximumNameLength).IsRequired();
        builder.Property(user => user.Role).HasConversion<int>().IsRequired();
    }
}
