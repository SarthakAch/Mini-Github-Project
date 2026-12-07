using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;

namespace AssignmentWorkflow.Data;

/// <summary>Persists users using the existing assignment database context.</summary>
public sealed class UserRepository : IUserRepository
{
    private readonly AssignmentDbContext context;

    /// <summary>Creates the repository with a scoped database context.</summary>
    public UserRepository(AssignmentDbContext context)
    {
        this.context = context;
    }

    /// <summary>Adds and saves the complete user, including the assigned role.</summary>
    public async Task AddAsync(User user, CancellationToken cancellationToken)
    {
        context.Users.Add(user);
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Reads a user without tracking changes.</summary>
    public Task<User?> FindAsync(Guid userId, CancellationToken cancellationToken)
    {
        return context.Users.AsNoTracking().SingleOrDefaultAsync(user => user.UserId == userId, cancellationToken);
    }

    /// <summary>Lists all registered users ordered by role then name without change tracking.</summary>
    public async Task<IReadOnlyList<User>> ListAllAsync(CancellationToken cancellationToken)
    {
        return await context.Users
            .AsNoTracking()
            .OrderBy(user => user.Role)
            .ThenBy(user => user.Name)
            .ToListAsync(cancellationToken);
    }
}
