using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;

namespace AssignmentWorkflow.Data;

/// <summary>Persists assignments using the shared assignment workflow database context.</summary>
public sealed class AssignmentRepository : IAssignmentRepository
{
    private readonly AssignmentDbContext context;

    /// <summary>Creates the repository with a scoped database context.</summary>
    public AssignmentRepository(AssignmentDbContext context)
    {
        this.context = context;
    }

    /// <summary>Adds and saves a new assignment.</summary>
    public async Task AddAsync(Assignment assignment, CancellationToken cancellationToken)
    {
        context.Assignments.Add(assignment);
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Reads an assignment without change tracking.</summary>
    public Task<Assignment?> FindAsync(Guid assignmentId, CancellationToken cancellationToken)
    {
        return context.Assignments
            .AsNoTracking()
            .SingleOrDefaultAsync(assignment => assignment.AssignmentId == assignmentId, cancellationToken);
    }

    /// <summary>Reads all available assignments ordered by due date then name without change tracking.</summary>
    public async Task<IReadOnlyList<Assignment>> ListAllAsync(CancellationToken cancellationToken)
    {
        return await context.Assignments
            .AsNoTracking()
            .OrderBy(assignment => assignment.DueDate)
            .ThenBy(assignment => assignment.Name)
            .ToListAsync(cancellationToken);
    }
}
