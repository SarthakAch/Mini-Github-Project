namespace AssignmentWorkflow.Domain;

/// <summary>Persistence operations for chronological submission history entries.</summary>
public interface ISubmissionHistoryRepository
{
    /// <summary>Persists a new submission history entry.</summary>
    Task AddAsync(SubmissionHistoryEntry entry, CancellationToken cancellationToken);

    /// <summary>Lists all history entries for a specific submission in chronological order.</summary>
    Task<IReadOnlyList<SubmissionHistoryEntry>> ListBySubmissionAsync(
        Guid submissionId,
        CancellationToken cancellationToken);

    /// <summary>Lists all history entries for an assignment in chronological order.</summary>
    Task<IReadOnlyList<SubmissionHistoryEntry>> ListByAssignmentAsync(
        Guid assignmentId,
        CancellationToken cancellationToken);
}
