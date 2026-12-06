namespace AssignmentWorkflow.Domain;

/// <summary>Raised when a student attempts to accept an assignment they have already accepted.</summary>
public sealed class DuplicateAssignmentAcceptanceException : Exception
{
    /// <summary>Creates the exception with the conflicting student and assignment identifiers.</summary>
    public DuplicateAssignmentAcceptanceException(Guid studentId, Guid assignmentId)
        : base("This assignment has already been accepted by the student.")
    {
        StudentId = studentId;
        AssignmentId = assignmentId;
    }

    /// <summary>The student who attempted the duplicate acceptance.</summary>
    public Guid StudentId { get; }

    /// <summary>The assignment that was already accepted.</summary>
    public Guid AssignmentId { get; }
}
