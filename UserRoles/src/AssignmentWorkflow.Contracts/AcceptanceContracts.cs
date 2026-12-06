namespace AssignmentWorkflow.Contracts;

/// <summary>Input for accepting an assignment on behalf of a student.</summary>
/// <param name="StudentId">The identifier of the student accepting the assignment.</param>
/// <param name="AssignmentId">The identifier of the assignment to accept.</param>
public sealed record AcceptAssignmentRequest(Guid StudentId, Guid AssignmentId);

/// <summary>Confirmation payload returned after creating a student repository record.</summary>
/// <param name="StudentRepositoryId">The generated repository record identifier.</param>
/// <param name="StudentId">The accepting student's identifier.</param>
/// <param name="AssignmentId">The accepted assignment's identifier.</param>
/// <param name="RepositoryName">The generated repository name.</param>
/// <param name="AcceptedAtUtc">The UTC timestamp when acceptance was recorded.</param>
/// <param name="ConfirmationMessage">User-facing confirmation message.</param>
public sealed record AssignmentAcceptanceResponse(
    Guid StudentRepositoryId,
    Guid StudentId,
    Guid AssignmentId,
    string RepositoryName,
    DateTimeOffset AcceptedAtUtc,
    string ConfirmationMessage);

/// <summary>Machine-readable error response returned when an assignment acceptance is rejected.</summary>
/// <param name="ErrorCode">Stable machine-readable error code.</param>
/// <param name="Message">Human-readable error explanation.</param>
/// <param name="StudentId">The student identifier from the request.</param>
/// <param name="AssignmentId">The assignment identifier from the request.</param>
public sealed record AcceptanceErrorResponse(
    string ErrorCode,
    string Message,
    Guid StudentId,
    Guid AssignmentId)
{
    /// <summary>Error code returned when the student has already accepted the assignment.</summary>
    public const string AlreadyAcceptedErrorCode = "ASSIGNMENT_ALREADY_ACCEPTED";
}
