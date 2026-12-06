using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AssignmentWorkflow.Data;

/// <summary>Creates a context for EF migration commands without a running API.</summary>
public sealed class AssignmentDbContextFactory : IDesignTimeDbContextFactory<AssignmentDbContext>
{
    /// <summary>The environment variable used for the SQL Server connection string.</summary>
    public const string ConnectionVariable = "ASSIGNMENT_DB_CONNECTION";

    /// <summary>Creates the migration context using an explicitly supplied connection.</summary>
    public AssignmentDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(connection))
        {
            throw new InvalidOperationException($"Set {ConnectionVariable} before running EF commands.");
        }
        var options = new DbContextOptionsBuilder<AssignmentDbContext>()
            .UseSqlServer(connection).Options;
        return new AssignmentDbContext(options);
    }
}
