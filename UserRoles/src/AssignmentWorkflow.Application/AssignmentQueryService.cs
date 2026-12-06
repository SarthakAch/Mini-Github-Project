using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Application;

/// <summary>Retrieves available assignments for student viewing without mixing write concerns.</summary>
public sealed class AssignmentQueryService
{
    private readonly IAssignmentRepository assignmentRepository;

    /// <summary>Creates the query service with its repository contract.</summary>
    public AssignmentQueryService(IAssignmentRepository assignmentRepository)
    {
        this.assignmentRepository = assignmentRepository;
    }

    /// <summary>Fetches all available assignments ordered by due date.</summary>
    public Task<IReadOnlyList<Assignment>> GetAvailableAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return assignmentRepository.ListAllAsync(cancellationToken);
    }
}
