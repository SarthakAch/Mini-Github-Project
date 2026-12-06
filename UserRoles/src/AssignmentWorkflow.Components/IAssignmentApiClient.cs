using AssignmentWorkflow.Contracts;

namespace AssignmentWorkflow.Components;

/// <summary>Outcome of submitting an assignment creation request to the Web API.</summary>
/// <param name="Succeeded">True when the API persisted the assignment.</param>
/// <param name="Assignment">The created assignment confirmation when successful.</param>
/// <param name="ErrorMessage">Server-supplied validation or error message when unsuccessful.</param>
public sealed record AssignmentSubmissionResult(
    bool Succeeded,
    AssignmentResponse? Assignment,
    string? ErrorMessage);

/// <summary>Outcome of fetching available assignments from the Web API.</summary>
/// <param name="Succeeded">True when the API returned the assignment list.</param>
/// <param name="Assignments">The retrieved assignments, or an empty list when none exist.</param>
/// <param name="ErrorMessage">Error message when the request fails.</param>
public sealed record AssignmentListResult(
    bool Succeeded,
    IReadOnlyList<AssignmentListItemResponse> Assignments,
    string? ErrorMessage);

/// <summary>Outcome of submitting a student assignment acceptance request to the Web API.</summary>
/// <param name="Succeeded">True when the API created the student repository record.</param>
/// <param name="Acceptance">The acceptance confirmation when successful.</param>
/// <param name="ErrorMessage">Server-supplied validation or error message when unsuccessful.</param>
/// <param name="ErrorCode">Optional machine-readable error code when the API rejects the request.</param>
public sealed record AssignmentAcceptanceResult(
    bool Succeeded,
    AssignmentAcceptanceResponse? Acceptance,
    string? ErrorMessage,
    string? ErrorCode = null);

/// <summary>HTTP client abstraction used by UI components to create, list, and accept assignments.</summary>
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
}
