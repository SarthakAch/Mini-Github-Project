namespace AssignmentWorkflow.Contracts;

/// <summary>Input for creating a new assignment.</summary>
/// <param name="InstructorId">The identifier of the instructor creating the assignment.</param>
/// <param name="Name">The assignment title.</param>
/// <param name="Description">The assignment instructions or summary.</param>
/// <param name="DueDate">The calendar due date (YYYY-MM-DD).</param>
public sealed record CreateAssignmentRequest(
    Guid InstructorId,
    string? Name,
    string? Description,
    DateOnly? DueDate);

/// <summary>Confirmation payload returned after persisting an assignment.</summary>
/// <param name="AssignmentId">The generated assignment identifier.</param>
/// <param name="InstructorId">The creating instructor's identifier.</param>
/// <param name="Name">The stored assignment title.</param>
/// <param name="Description">The stored assignment description.</param>
/// <param name="DueDate">The stored calendar due date.</param>
/// <param name="CreatedAtUtc">The UTC creation timestamp.</param>
/// <param name="ConfirmationMessage">User-facing confirmation message.</param>
public sealed record AssignmentResponse(
    Guid AssignmentId,
    Guid InstructorId,
    string Name,
    string Description,
    DateOnly DueDate,
    DateTimeOffset CreatedAtUtc,
    string ConfirmationMessage);

/// <summary>Summary projection for displaying an available assignment in a list.</summary>
/// <param name="AssignmentId">The assignment identifier.</param>
/// <param name="InstructorId">The creating instructor's identifier.</param>
/// <param name="Name">The assignment title.</param>
/// <param name="Description">The assignment instructions or summary.</param>
/// <param name="DueDate">The calendar due date (YYYY-MM-DD).</param>
/// <param name="CreatedAtUtc">The UTC creation timestamp.</param>
public sealed record AssignmentListItemResponse(
    Guid AssignmentId,
    Guid InstructorId,
    string Name,
    string Description,
    DateOnly DueDate,
    DateTimeOffset CreatedAtUtc);
