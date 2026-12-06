using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Application;

/// <summary>Coordinates student and assignment verification, persists a repository record, and enqueues an event.</summary>
public sealed class AssignmentAcceptanceService
{
    private readonly IStudentRepositoryStore repositoryStore;
    private readonly IUserRepository userRepository;
    private readonly IAssignmentRepository assignmentRepository;
    private readonly IAssignmentEventQueue eventQueue;
    private readonly TimeProvider timeProvider;

    /// <summary>Creates the service with its repository contracts, event queue, and clock abstraction.</summary>
    public AssignmentAcceptanceService(
        IStudentRepositoryStore repositoryStore,
        IUserRepository userRepository,
        IAssignmentRepository assignmentRepository,
        IAssignmentEventQueue eventQueue,
        TimeProvider timeProvider)
    {
        this.repositoryStore = repositoryStore;
        this.userRepository = userRepository;
        this.assignmentRepository = assignmentRepository;
        this.eventQueue = eventQueue;
        this.timeProvider = timeProvider;
    }

    /// <summary>Validates the student and assignment, persists a StudentRepository record, and enqueues an event.</summary>
    /// <exception cref="ArgumentException">The student or assignment identifier is empty.</exception>
    /// <exception cref="KeyNotFoundException">The student or assignment does not exist.</exception>
    /// <exception cref="UnauthorizedAccessException">The user is not a student.</exception>
    /// <exception cref="DuplicateAssignmentAcceptanceException">The student has already accepted this assignment.</exception>
    public async Task<StudentRepository> AcceptAsync(
        Guid studentId,
        Guid assignmentId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (studentId == Guid.Empty)
        {
            throw new ArgumentException("A student identifier is required.", nameof(studentId));
        }

        if (assignmentId == Guid.Empty)
        {
            throw new ArgumentException("An assignment identifier is required.", nameof(assignmentId));
        }

        var student = await userRepository.FindAsync(studentId, cancellationToken);
        if (student is null)
        {
            throw new KeyNotFoundException($"Student '{studentId}' was not found.");
        }

        var assignment = await assignmentRepository.FindAsync(assignmentId, cancellationToken);
        if (assignment is null)
        {
            throw new KeyNotFoundException($"Assignment '{assignmentId}' was not found.");
        }

        if (await repositoryStore.ExistsAsync(studentId, assignmentId, cancellationToken))
        {
            throw new DuplicateAssignmentAcceptanceException(studentId, assignmentId);
        }

        var record = new StudentRepository(student, assignment, timeProvider.GetUtcNow());
        await repositoryStore.AddAsync(record, cancellationToken);

        var acceptedEvent = new AssignmentAcceptedEvent(
            record.StudentRepositoryId,
            record.StudentId,
            record.AssignmentId,
            record.RepositoryName,
            record.AcceptedAtUtc);
        await eventQueue.EnqueueAsync(acceptedEvent, cancellationToken);

        return record;
    }

    /// <summary>Retrieves a persisted acceptance record by identifier.</summary>
    public Task<StudentRepository?> FindAsync(Guid studentRepositoryId, CancellationToken cancellationToken)
    {
        return repositoryStore.FindAsync(studentRepositoryId, cancellationToken);
    }
}
