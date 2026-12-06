using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Application;

/// <summary>Coordinates instructor lookup, domain validation, and assignment persistence.</summary>
public sealed class AssignmentCreationService
{
    private readonly IAssignmentRepository assignmentRepository;
    private readonly IUserRepository userRepository;
    private readonly TimeProvider timeProvider;

    /// <summary>Creates the service with its repositories and clock abstraction.</summary>
    public AssignmentCreationService(
        IAssignmentRepository assignmentRepository,
        IUserRepository userRepository,
        TimeProvider timeProvider)
    {
        this.assignmentRepository = assignmentRepository;
        this.userRepository = userRepository;
        this.timeProvider = timeProvider;
    }

    /// <summary>Validates instructor authorization and assignment invariants, then persists the assignment.</summary>
    /// <exception cref="ArgumentException">One or more required fields are missing or invalid.</exception>
    /// <exception cref="KeyNotFoundException">The specified instructor does not exist.</exception>
    /// <exception cref="UnauthorizedAccessException">The specified user is not an instructor.</exception>
    public async Task<Assignment> CreateAsync(
        Guid instructorId,
        string? name,
        string? description,
        DateOnly? dueDate,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (instructorId == Guid.Empty)
        {
            throw new ArgumentException("An instructor identifier is required.", nameof(instructorId));
        }

        if (dueDate is null)
        {
            throw new ArgumentException("A valid due date is required.", nameof(dueDate));
        }

        var instructor = await userRepository.FindAsync(instructorId, cancellationToken);
        if (instructor is null)
        {
            throw new KeyNotFoundException($"Instructor '{instructorId}' was not found.");
        }

        var nowUtc = timeProvider.GetUtcNow();
        var todayUtc = DateOnly.FromDateTime(nowUtc.UtcDateTime);
        var assignment = new Assignment(instructor, name!, description!, dueDate.Value, todayUtc, nowUtc);

        await assignmentRepository.AddAsync(assignment, cancellationToken);
        return assignment;
    }

    /// <summary>Retrieves a persisted assignment by identifier.</summary>
    public Task<Assignment?> FindAsync(Guid assignmentId, CancellationToken cancellationToken)
    {
        return assignmentRepository.FindAsync(assignmentId, cancellationToken);
    }
}
