namespace AssignmentWorkflow.Domain;

/// <summary>An assignment created by an instructor with a name, description, and due date.</summary>
public sealed class Assignment
{
    /// <summary>The maximum number of characters allowed in an assignment name.</summary>
    public const int MaximumNameLength = 200;

    /// <summary>The maximum number of characters allowed in an assignment description.</summary>
    public const int MaximumDescriptionLength = 2000;

    // Required by EF Core when materializing a stored assignment.
    private Assignment() { }

    /// <summary>Creates an assignment after enforcing instructor role and field invariants.</summary>
    /// <param name="instructor">The user creating the assignment; must have the Instructor role.</param>
    /// <param name="name">The assignment title.</param>
    /// <param name="description">Instructions or details for students.</param>
    /// <param name="dueDate">The calendar due date (must be today or in the future).</param>
    /// <param name="currentUtcDate">The current UTC calendar date supplied by the application clock.</param>
    /// <param name="createdAtUtc">The UTC timestamp when the assignment is created.</param>
    /// <exception cref="ArgumentNullException">The instructor is null.</exception>
    /// <exception cref="UnauthorizedAccessException">The user is not an instructor.</exception>
    /// <exception cref="ArgumentException">The name, description, or due date is invalid.</exception>
    public Assignment(
        User instructor,
        string name,
        string description,
        DateOnly dueDate,
        DateOnly currentUtcDate,
        DateTimeOffset createdAtUtc)
    {
        ArgumentNullException.ThrowIfNull(instructor);

        if (instructor.Role != UserRole.Instructor)
        {
            throw new UnauthorizedAccessException("Only users with the Instructor role can create assignments.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmedName = name.Trim();
        if (trimmedName.Length > MaximumNameLength)
        {
            throw new ArgumentException($"Name must be at most {MaximumNameLength} characters.", nameof(name));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        var trimmedDescription = description.Trim();
        if (trimmedDescription.Length > MaximumDescriptionLength)
        {
            throw new ArgumentException(
                $"Description must be at most {MaximumDescriptionLength} characters.",
                nameof(description));
        }

        if (dueDate == default)
        {
            throw new ArgumentException("Due date must be a valid date.", nameof(dueDate));
        }

        if (dueDate < currentUtcDate)
        {
            throw new ArgumentException("Due date cannot be in the past.", nameof(dueDate));
        }

        AssignmentId = Guid.NewGuid();
        InstructorId = instructor.UserId;
        Name = trimmedName;
        Description = trimmedDescription;
        DueDate = dueDate;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>The unique assignment identifier.</summary>
    public Guid AssignmentId { get; private set; }

    /// <summary>The identifier of the instructor who created the assignment.</summary>
    public Guid InstructorId { get; private set; }

    /// <summary>The assignment name.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>The assignment description.</summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>The calendar date on which the assignment is due.</summary>
    public DateOnly DueDate { get; private set; }

    /// <summary>The UTC timestamp when the assignment was created.</summary>
    public DateTimeOffset CreatedAtUtc { get; private set; }
}
