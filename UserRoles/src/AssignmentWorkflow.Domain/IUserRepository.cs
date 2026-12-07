namespace AssignmentWorkflow.Domain;

/// <summary>Persistence operations required by user registration.</summary>
public interface IUserRepository
{
    /// <summary>Saves a new user before returning.</summary>
    Task AddAsync(User user, CancellationToken cancellationToken);

    /// <summary>Finds a user by identifier, or returns null.</summary>
    Task<User?> FindAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Lists all registered users ordered by role then name.</summary>
    Task<IReadOnlyList<User>> ListAllAsync(CancellationToken cancellationToken);
}
