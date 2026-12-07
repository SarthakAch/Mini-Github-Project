using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Application;

/// <summary>Pairs a persisted submission with its assignment's due date for timeliness reporting.</summary>
/// <param name="Submission">The persisted submission entity.</param>
/// <param name="AssignmentDueDate">The target assignment's due date.</param>
public sealed record SubmissionWithDueDate(Submission Submission, DateOnly AssignmentDueDate);

/// <summary>Coordinates repository URL validation, immutable timestamping, history logging, and timeliness checks.</summary>
public sealed class SubmissionService
{
    private readonly ISubmissionRepository submissionRepository;
    private readonly ISubmissionHistoryRepository historyRepository;
    private readonly IUserRepository userRepository;
    private readonly IAssignmentRepository assignmentRepository;
    private readonly TimeProvider timeProvider;

    /// <summary>Creates the service with its repositories and clock abstraction.</summary>
    public SubmissionService(
        ISubmissionRepository submissionRepository,
        ISubmissionHistoryRepository historyRepository,
        IUserRepository userRepository,
        IAssignmentRepository assignmentRepository,
        TimeProvider timeProvider)
    {
        this.submissionRepository = submissionRepository;
        this.historyRepository = historyRepository;
        this.userRepository = userRepository;
        this.assignmentRepository = assignmentRepository;
        this.timeProvider = timeProvider;
    }

    /// <summary>Records a new submission (supporting multiple resubmissions) with an immutable UTC timestamp.</summary>
    /// <exception cref="ArgumentException">Identifiers or repository URL are invalid.</exception>
    /// <exception cref="KeyNotFoundException">The student or assignment does not exist.</exception>
    /// <exception cref="UnauthorizedAccessException">The user is not a student.</exception>
    public async Task<SubmissionWithDueDate> SubmitAsync(
        Guid studentId,
        Guid assignmentId,
        string? repositoryUrl,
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

        var priorLatest = await submissionRepository.FindLatestAsync(studentId, assignmentId, cancellationToken);
        var nowUtc = timeProvider.GetUtcNow();
        var submission = new Submission(student, assignment, repositoryUrl!, nowUtc);
        await submissionRepository.AddAsync(submission, cancellationToken);

        var action = priorLatest is null
            ? SubmissionHistoryEntry.SubmittedAction
            : SubmissionHistoryEntry.ResubmittedAction;
        var historyEntry = new SubmissionHistoryEntry(submission.SubmissionId, assignment.AssignmentId, action, nowUtc);
        await historyRepository.AddAsync(historyEntry, cancellationToken);

        return new SubmissionWithDueDate(submission, assignment.DueDate);
    }

    /// <summary>Retrieves a submission by identifier along with its assignment's due date.</summary>
    public async Task<SubmissionWithDueDate?> FindAsync(Guid submissionId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var submission = await submissionRepository.FindAsync(submissionId, cancellationToken);
        if (submission is null)
        {
            return null;
        }

        var assignment = await assignmentRepository.FindAsync(submission.AssignmentId, cancellationToken);
        if (assignment is null)
        {
            return null;
        }

        return new SubmissionWithDueDate(submission, assignment.DueDate);
    }

    /// <summary>Retrieves the latest submission and due-date timeliness status for a student and assignment.</summary>
    public async Task<SubmissionWithDueDate?> GetLatestAsync(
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

        var assignment = await assignmentRepository.FindAsync(assignmentId, cancellationToken);
        if (assignment is null)
        {
            throw new KeyNotFoundException($"Assignment '{assignmentId}' was not found.");
        }

        var latest = await submissionRepository.FindLatestAsync(studentId, assignmentId, cancellationToken);
        if (latest is null)
        {
            return null;
        }

        return new SubmissionWithDueDate(latest, assignment.DueDate);
    }
}
