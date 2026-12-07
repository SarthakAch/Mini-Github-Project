namespace AssignmentWorkflow.Domain;

/// <summary>Persistence operations for student assignment submissions.</summary>
public interface ISubmissionRepository
{
    /// <summary>Persists a new immutable submission record.</summary>
    Task AddAsync(Submission submission, CancellationToken cancellationToken);

    /// <summary>Finds a submission by identifier, or returns null.</summary>
    Task<Submission?> FindAsync(Guid submissionId, CancellationToken cancellationToken);

    /// <summary>Finds the most recent submission for a student and assignment, or returns null.</summary>
    Task<Submission?> FindLatestAsync(Guid studentId, Guid assignmentId, CancellationToken cancellationToken);

    /// <summary>Lists all submissions for a student and assignment ordered newest first.</summary>
    Task<IReadOnlyList<Submission>> ListByStudentAndAssignmentAsync(
        Guid studentId,
        Guid assignmentId,
        CancellationToken cancellationToken);

    /// <summary>Lists all submissions for an assignment ordered newest first.</summary>
    Task<IReadOnlyList<Submission>> ListByAssignmentAsync(
        Guid assignmentId,
        CancellationToken cancellationToken);

    /// <summary>Persists updates to an existing submission (such as review status).</summary>
    Task UpdateAsync(Submission submission, CancellationToken cancellationToken);
}
