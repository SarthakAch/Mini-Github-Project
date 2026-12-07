using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;

namespace AssignmentWorkflow.Data;

/// <summary>The database context for assignment workflow data.</summary>
public sealed class AssignmentDbContext : DbContext
{
    /// <summary>Creates a context with options supplied through dependency injection.</summary>
    public AssignmentDbContext(DbContextOptions<AssignmentDbContext> options) : base(options) { }

    /// <summary>Users persisted in the database.</summary>
    public DbSet<User> Users => Set<User>();

    /// <summary>Assignments created by instructors.</summary>
    public DbSet<Assignment> Assignments => Set<Assignment>();

    /// <summary>Repository records created when students accept assignments.</summary>
    public DbSet<StudentRepository> StudentRepositories => Set<StudentRepository>();

    /// <summary>Notifications generated asynchronously by the background event worker.</summary>
    public DbSet<Notification> Notifications => Set<Notification>();

    /// <summary>Student assignment submissions with immutable timestamps.</summary>
    public DbSet<Submission> Submissions => Set<Submission>();

    /// <summary>Chronological submission lifecycle audit entries.</summary>
    public DbSet<SubmissionHistoryEntry> SubmissionHistoryEntries => Set<SubmissionHistoryEntry>();

    /// <summary>Applies entity mappings.</summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new AssignmentConfiguration());
        modelBuilder.ApplyConfiguration(new StudentRepositoryConfiguration());
        modelBuilder.ApplyConfiguration(new NotificationConfiguration());
        modelBuilder.ApplyConfiguration(new SubmissionConfiguration());
        modelBuilder.ApplyConfiguration(new SubmissionHistoryConfiguration());
    }
}
