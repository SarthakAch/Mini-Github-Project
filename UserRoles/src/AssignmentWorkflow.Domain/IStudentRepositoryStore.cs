namespace AssignmentWorkflow.Domain;

/// <summary>Persistence operations for student assignment repository records.</summary>
public interface IStudentRepositoryStore
{
    /// <summary>Persists a new student repository record before returning.</summary>
    Task AddAsync(StudentRepository repository, CancellationToken cancellationToken);

    /// <summary>Finds a student repository record by identifier, or returns null.</summary>
    Task<StudentRepository?> FindAsync(Guid studentRepositoryId, CancellationToken cancellationToken);

    /// <summary>Returns true if the student has already accepted the assignment.</summary>
    Task<bool> ExistsAsync(Guid studentId, Guid assignmentId, CancellationToken cancellationToken);
}
