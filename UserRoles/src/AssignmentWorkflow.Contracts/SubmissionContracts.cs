using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Contracts;

/// <summary>Input for submitting a repository URL for an assignment.</summary>
/// <param name="StudentId">The student submitting the work.</param>
/// <param name="AssignmentId">The target assignment.</param>
/// <param name="RepositoryUrl">The student's repository URL.</param>
public sealed record SubmitAssignmentRequest(
    Guid StudentId,
    Guid AssignmentId,
    string? RepositoryUrl);

/// <summary>Confirmation and timeliness payload for a recorded assignment submission.</summary>
/// <param name="SubmissionId">The unique submission identifier.</param>
/// <param name="StudentId">The student who submitted the work.</param>
/// <param name="AssignmentId">The target assignment.</param>
/// <param name="RepositoryUrl">The validated repository URL.</param>
/// <param name="SubmittedAtUtc">The immutable UTC submission timestamp.</param>
/// <param name="AssignmentDueDate">The assignment's calendar due date.</param>
/// <param name="IsLate">True if submitted after the assignment due date.</param>
/// <param name="TimelinessStatus">Human-readable timeliness label ("On Time" or "Late").</param>
/// <param name="Status">Current instructor review status.</param>
public sealed record SubmissionResponse(
    Guid SubmissionId,
    Guid StudentId,
    Guid AssignmentId,
    string RepositoryUrl,
    DateTimeOffset SubmittedAtUtc,
    DateOnly AssignmentDueDate,
    bool IsLate,
    string TimelinessStatus,
    SubmissionReviewStatus Status);
