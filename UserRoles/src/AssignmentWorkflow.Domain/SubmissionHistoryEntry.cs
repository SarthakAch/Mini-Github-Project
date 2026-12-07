namespace AssignmentWorkflow.Domain;

/// <summary>An immutable chronological audit entry recording a submission lifecycle event.</summary>
public sealed class SubmissionHistoryEntry
{
    /// <summary>Action label recorded for a student's initial submission.</summary>
    public const string SubmittedAction = "Submitted";

    /// <summary>Action label recorded when a student submits an updated version.</summary>
    public const string ResubmittedAction = "Resubmitted";

    /// <summary>Action label recorded when an instructor marks a submission as reviewed.</summary>
    public const string ReviewedAction = "Reviewed";

    /// <summary>The maximum number of characters allowed in an action label.</summary>
    public const int MaximumActionLength = 50;

    // Required by EF Core when materializing a stored history entry.
    private SubmissionHistoryEntry() { }

    /// <summary>Creates a chronological history entry for a submission event.</summary>
    public SubmissionHistoryEntry(
        Guid submissionId,
        Guid assignmentId,
        string action,
        DateTimeOffset occurredAtUtc)
    {
        if (submissionId == Guid.Empty)
        {
            throw new ArgumentException("A submission identifier is required.", nameof(submissionId));
        }

        if (assignmentId == Guid.Empty)
        {
            throw new ArgumentException("An assignment identifier is required.", nameof(assignmentId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        var trimmed = action.Trim();
        if (trimmed.Length > MaximumActionLength)
        {
            throw new ArgumentException($"Action must be at most {MaximumActionLength} characters.", nameof(action));
        }

        if (occurredAtUtc == default)
        {
            throw new ArgumentException("A valid event timestamp is required.", nameof(occurredAtUtc));
        }

        SubmissionHistoryEntryId = Guid.NewGuid();
        SubmissionId = submissionId;
        AssignmentId = assignmentId;
        Action = trimmed;
        OccurredAtUtc = occurredAtUtc;
    }

    /// <summary>The unique history entry identifier.</summary>
    public Guid SubmissionHistoryEntryId { get; private set; }

    /// <summary>The related submission identifier.</summary>
    public Guid SubmissionId { get; private set; }

    /// <summary>The related assignment identifier.</summary>
    public Guid AssignmentId { get; private set; }

    /// <summary>The lifecycle action taken (Submitted, Resubmitted, Reviewed).</summary>
    public string Action { get; private set; } = string.Empty;

    /// <summary>The UTC timestamp when the action occurred.</summary>
    public DateTimeOffset OccurredAtUtc { get; private set; }
}
