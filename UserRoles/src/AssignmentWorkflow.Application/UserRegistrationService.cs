using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Application;

/// <summary>Coordinates user creation and retrieval using the domain and repository contract.</summary>
public sealed class UserRegistrationService
{
    private readonly IUserRepository repository;

    /// <summary>Creates the service with its repository.</summary>
    public UserRegistrationService(IUserRepository repository)
    {
        this.repository = repository;
    }

    /// <summary>Validates the user through the domain entity and persists it.</summary>
    /// <exception cref="ArgumentException">The name or role is missing or invalid.</exception>
    public async Task<User> RegisterAsync(string? name, UserRole? role, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (role is null)
        {
            throw new ArgumentException("A user role is required.", nameof(role));
        }
        var user = new User(name!, role.Value);
        await repository.AddAsync(user, cancellationToken);
        return user;
    }

    /// <summary>Retrieves a persisted user.</summary>
    public Task<User?> FindAsync(Guid userId, CancellationToken cancellationToken)
    {
        return repository.FindAsync(userId, cancellationToken);
    }

    /// <summary>Lists all registered users.</summary>
    public Task<IReadOnlyList<User>> ListAllAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return repository.ListAllAsync(cancellationToken);
    }
}
