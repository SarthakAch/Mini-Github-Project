using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Contracts;

/// <summary>Submission entry displayed in an instructor's assignment review list.</summary>
public sealed record AssignmentSubmissionListItemResponse(
    Guid SubmissionId,
    Guid StudentId,
    string StudentName,
    Guid AssignmentId,
    string RepositoryUrl,
    DateTimeOffset SubmittedAtUtc,
    DateOnly AssignmentDueDate,
    bool IsLate,
    string TimelinessStatus,
    SubmissionReviewStatus Status);

/// <summary>Request payload for an instructor to mark a submission as reviewed.</summary>
/// <param name="InstructorId">The reviewing instructor's identifier.</param>
/// <param name="Status">The target review status (Reviewed).</param>
public sealed record ReviewSubmissionRequest(
    Guid InstructorId,
    SubmissionReviewStatus Status);

/// <summary>Chronological event entry in a submission's history log.</summary>
public sealed record SubmissionHistoryEntryResponse(
    Guid SubmissionHistoryEntryId,
    Guid SubmissionId,
    Guid AssignmentId,
    string Action,
    DateTimeOffset OccurredAtUtc);
