namespace AssignmentWorkflow.Domain;

/// <summary>A user with a name and an explicitly assigned role.</summary>
public sealed class User
{
    /// <summary>The maximum number of characters in a user's name.</summary>
    public const int MaximumNameLength = 100;

    // Required by EF Core when materializing a stored user.
    private User() { }

    /// <summary>Creates a user with a valid name and supported role.</summary>
    /// <param name="name">The user's display name.</param>
    /// <param name="role">The role assigned when this user is created.</param>
    /// <exception cref="ArgumentException">The name is blank or too long.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The role is undefined.</exception>
    public User(string name, UserRole role)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmedName = name.Trim();
        if (trimmedName.Length > MaximumNameLength)
        {
            throw new ArgumentException($"Name must be at most {MaximumNameLength} characters.", nameof(name));
        }

        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role), role, "Choose Instructor or Student.");
        }

        UserId = Guid.NewGuid();
        Name = trimmedName;
        Role = role;
    }

    /// <summary>The unique user identifier.</summary>
    public Guid UserId { get; private set; }

    /// <summary>The user's display name.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>The role assigned to the user.</summary>
    public UserRole Role { get; private set; }
}
