namespace AssignmentWorkflow.Domain;

/// <summary>Persistence operations required for instructor-created assignments.</summary>
public interface IAssignmentRepository
{
    /// <summary>Persists a new assignment before returning.</summary>
    Task AddAsync(Assignment assignment, CancellationToken cancellationToken);

    /// <summary>Finds an assignment by identifier, or returns null.</summary>
    Task<Assignment?> FindAsync(Guid assignmentId, CancellationToken cancellationToken);

    /// <summary>Returns all available assignments ordered by due date.</summary>
    Task<IReadOnlyList<Assignment>> ListAllAsync(CancellationToken cancellationToken);
}
