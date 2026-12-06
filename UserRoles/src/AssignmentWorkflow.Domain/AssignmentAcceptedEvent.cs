namespace AssignmentWorkflow.Domain;

/// <summary>Domain event raised when a student accepts an assignment.</summary>
/// <param name="StudentRepositoryId">The created student repository record identifier.</param>
/// <param name="StudentId">The student who accepted the assignment.</param>
/// <param name="AssignmentId">The accepted assignment identifier.</param>
/// <param name="RepositoryName">The generated repository name.</param>
/// <param name="OccurredAtUtc">The UTC timestamp when acceptance occurred.</param>
public sealed record AssignmentAcceptedEvent(
    Guid StudentRepositoryId,
    Guid StudentId,
    Guid AssignmentId,
    string RepositoryName,
    DateTimeOffset OccurredAtUtc);
