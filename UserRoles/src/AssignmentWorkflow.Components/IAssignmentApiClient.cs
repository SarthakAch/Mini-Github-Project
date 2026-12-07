using AssignmentWorkflow.Contracts;

namespace AssignmentWorkflow.Components;

/// <summary>Outcome of submitting an assignment creation request to the Web API.</summary>
public sealed record AssignmentSubmissionResult(
    bool Succeeded,
    AssignmentResponse? Assignment,
    string? ErrorMessage);

/// <summary>Outcome of fetching available assignments from the Web API.</summary>
public sealed record AssignmentListResult(
    bool Succeeded,
    IReadOnlyList<AssignmentListItemResponse> Assignments,
    string? ErrorMessage);

/// <summary>Outcome of submitting a student assignment acceptance request to the Web API.</summary>
public sealed record AssignmentAcceptanceResult(
    bool Succeeded,
    AssignmentAcceptanceResponse? Acceptance,
    string? ErrorMessage,
    string? ErrorCode = null);

/// <summary>Outcome of submitting a repository URL or retrieving latest submission timeliness status.</summary>
public sealed record StudentSubmissionResult(
    bool Succeeded,
    SubmissionResponse? Submission,
    string? ErrorMessage);

/// <summary>Outcome of retrieving all submissions for an assignment for instructor review.</summary>
public sealed record AssignmentSubmissionsListResult(
    bool Succeeded,
    IReadOnlyList<AssignmentSubmissionListItemResponse> Submissions,
    string? ErrorMessage);

/// <summary>Outcome of retrieving chronological history entries for a submission.</summary>
public sealed record SubmissionHistoryResult(
    bool Succeeded,
    IReadOnlyList<SubmissionHistoryEntryResponse> Entries,
    string? ErrorMessage);

/// <summary>HTTP client abstraction used by UI components across the assignment workflow.</summary>
public interface IAssignmentApiClient
{
    /// <summary>Submits a new assignment to the Web API.</summary>
    Task<AssignmentSubmissionResult> CreateAssignmentAsync(
        CreateAssignmentRequest request,
        CancellationToken cancellationToken);

    /// <summary>Retrieves all available assignments from the Web API.</summary>
    Task<AssignmentListResult> GetAssignmentsAsync(CancellationToken cancellationToken);

    /// <summary>Submits a student assignment acceptance request to the Web API.</summary>
    Task<AssignmentAcceptanceResult> AcceptAssignmentAsync(
        AcceptAssignmentRequest request,
        CancellationToken cancellationToken);

    /// <summary>Submits a repository URL for an assignment.</summary>
    Task<StudentSubmissionResult> SubmitAssignmentAsync(
        SubmitAssignmentRequest request,
        CancellationToken cancellationToken);

    /// <summary>Retrieves the latest submission and timeliness status for a student and assignment.</summary>
    Task<StudentSubmissionResult> GetLatestSubmissionAsync(
        Guid studentId,
        Guid assignmentId,
        CancellationToken cancellationToken);

    /// <summary>Lists all submissions for an assignment for instructor review.</summary>
    Task<AssignmentSubmissionsListResult> GetAssignmentSubmissionsAsync(
        Guid assignmentId,
        CancellationToken cancellationToken);

    /// <summary>Marks a submission as Reviewed on behalf of an instructor.</summary>
    Task<StudentSubmissionResult> MarkSubmissionReviewedAsync(
        Guid submissionId,
        ReviewSubmissionRequest request,
        CancellationToken cancellationToken);

    /// <summary>Retrieves chronological history entries for a specific submission.</summary>
    Task<SubmissionHistoryResult> GetSubmissionHistoryAsync(
        Guid submissionId,
        CancellationToken cancellationToken);
}
