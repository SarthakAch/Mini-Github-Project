using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Application;

/// <summary>Enriched submission entry for instructor review lists.</summary>
public sealed record InstructorSubmissionSummary(
    Submission Submission,
    string StudentName,
    DateOnly AssignmentDueDate);

/// <summary>Coordinates instructor review workflows: viewing submissions, marking reviewed, and reading history.</summary>
public sealed class InstructorReviewService
{
    private readonly ISubmissionRepository submissionRepository;
    private readonly ISubmissionHistoryRepository historyRepository;
    private readonly IAssignmentRepository assignmentRepository;
    private readonly IUserRepository userRepository;
    private readonly TimeProvider timeProvider;

    /// <summary>Creates the review service with its repositories and clock abstraction.</summary>
    public InstructorReviewService(
        ISubmissionRepository submissionRepository,
        ISubmissionHistoryRepository historyRepository,
        IAssignmentRepository assignmentRepository,
        IUserRepository userRepository,
        TimeProvider timeProvider)
    {
        this.submissionRepository = submissionRepository;
        this.historyRepository = historyRepository;
        this.assignmentRepository = assignmentRepository;
        this.userRepository = userRepository;
        this.timeProvider = timeProvider;
    }

    /// <summary>Lists all submissions for an assignment along with student display names.</summary>
    /// <exception cref="KeyNotFoundException">The assignment does not exist.</exception>
    public async Task<IReadOnlyList<InstructorSubmissionSummary>> ListAssignmentSubmissionsAsync(
        Guid assignmentId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var assignment = await assignmentRepository.FindAsync(assignmentId, cancellationToken);
        if (assignment is null)
        {
            throw new KeyNotFoundException($"Assignment '{assignmentId}' was not found.");
        }

        var submissions = await submissionRepository.ListByAssignmentAsync(assignmentId, cancellationToken);
        var studentNames = new Dictionary<Guid, string>();
        var results = new List<InstructorSubmissionSummary>(submissions.Count);

        foreach (var submission in submissions)
        {
            if (!studentNames.TryGetValue(submission.StudentId, out var studentName))
            {
                var student = await userRepository.FindAsync(submission.StudentId, cancellationToken);
                studentName = student?.Name ?? "Unknown Student";
                studentNames[submission.StudentId] = studentName;
            }

            results.Add(new InstructorSubmissionSummary(submission, studentName, assignment.DueDate));
        }

        return results;
    }

    /// <summary>Marks a submission as Reviewed by a verified instructor and records a history entry.</summary>
    /// <exception cref="ArgumentException">Identifiers or requested status are invalid.</exception>
    /// <exception cref="KeyNotFoundException">The instructor or submission does not exist.</exception>
    /// <exception cref="UnauthorizedAccessException">The caller is not an instructor.</exception>
    public async Task<SubmissionWithDueDate> MarkReviewedAsync(
        Guid submissionId,
        Guid instructorId,
        SubmissionReviewStatus desiredStatus,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (submissionId == Guid.Empty)
        {
            throw new ArgumentException("A submission identifier is required.", nameof(submissionId));
        }

        if (instructorId == Guid.Empty)
        {
            throw new ArgumentException("An instructor identifier is required.", nameof(instructorId));
        }

        if (desiredStatus != SubmissionReviewStatus.Reviewed)
        {
            throw new ArgumentException("Only marking a submission as Reviewed is supported.", nameof(desiredStatus));
        }

        var instructor = await userRepository.FindAsync(instructorId, cancellationToken);
        if (instructor is null)
        {
            throw new KeyNotFoundException($"Instructor '{instructorId}' was not found.");
        }

        if (instructor.Role != UserRole.Instructor)
        {
            throw new UnauthorizedAccessException("Only users with the Instructor role can review submissions.");
        }

        var submission = await submissionRepository.FindAsync(submissionId, cancellationToken);
        if (submission is null)
        {
            throw new KeyNotFoundException($"Submission '{submissionId}' was not found.");
        }

        var assignment = await assignmentRepository.FindAsync(submission.AssignmentId, cancellationToken);
        if (assignment is null)
        {
            throw new KeyNotFoundException($"Assignment '{submission.AssignmentId}' was not found.");
        }

        submission.MarkReviewed();
        await submissionRepository.UpdateAsync(submission, cancellationToken);

        var entry = new SubmissionHistoryEntry(
            submission.SubmissionId,
            submission.AssignmentId,
            SubmissionHistoryEntry.ReviewedAction,
            timeProvider.GetUtcNow());
        await historyRepository.AddAsync(entry, cancellationToken);

        return new SubmissionWithDueDate(submission, assignment.DueDate);
    }

    /// <summary>Returns the chronological history log for a specific submission.</summary>
    /// <exception cref="KeyNotFoundException">The submission does not exist.</exception>
    public async Task<IReadOnlyList<SubmissionHistoryEntry>> GetSubmissionHistoryAsync(
        Guid submissionId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var submission = await submissionRepository.FindAsync(submissionId, cancellationToken);
        if (submission is null)
        {
            throw new KeyNotFoundException($"Submission '{submissionId}' was not found.");
        }

        return await historyRepository.ListBySubmissionAsync(submissionId, cancellationToken);
    }

    /// <summary>Returns the chronological submission history log across an entire assignment.</summary>
    /// <exception cref="KeyNotFoundException">The assignment does not exist.</exception>
    public async Task<IReadOnlyList<SubmissionHistoryEntry>> GetAssignmentHistoryAsync(
        Guid assignmentId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var assignment = await assignmentRepository.FindAsync(assignmentId, cancellationToken);
        if (assignment is null)
        {
            throw new KeyNotFoundException($"Assignment '{assignmentId}' was not found.");
        }

        return await historyRepository.ListByAssignmentAsync(assignmentId, cancellationToken);
    }
}
