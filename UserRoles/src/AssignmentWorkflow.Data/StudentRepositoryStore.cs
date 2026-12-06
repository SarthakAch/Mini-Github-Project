using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;

namespace AssignmentWorkflow.Data;

/// <summary>Persists student repository records using the shared database context.</summary>
public sealed class StudentRepositoryStore : IStudentRepositoryStore
{
    private readonly AssignmentDbContext context;

    /// <summary>Creates the store with a scoped database context.</summary>
    public StudentRepositoryStore(AssignmentDbContext context)
    {
        this.context = context;
    }

    /// <summary>Adds and saves a new student repository record, translating unique-constraint races.</summary>
    public async Task AddAsync(StudentRepository repository, CancellationToken cancellationToken)
    {
        context.StudentRepositories.Add(repository);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (await ExistsAsync(repository.StudentId, repository.AssignmentId, cancellationToken))
            {
                throw new DuplicateAssignmentAcceptanceException(repository.StudentId, repository.AssignmentId);
            }

            throw;
        }
    }

    /// <summary>Reads a student repository record without change tracking.</summary>
    public Task<StudentRepository?> FindAsync(Guid studentRepositoryId, CancellationToken cancellationToken)
    {
        return context.StudentRepositories
            .AsNoTracking()
            .SingleOrDefaultAsync(record => record.StudentRepositoryId == studentRepositoryId, cancellationToken);
    }

    /// <summary>Checks whether a student has already accepted the specified assignment.</summary>
    public Task<bool> ExistsAsync(Guid studentId, Guid assignmentId, CancellationToken cancellationToken)
    {
        return context.StudentRepositories
            .AsNoTracking()
            .AnyAsync(
                record => record.StudentId == studentId && record.AssignmentId == assignmentId,
                cancellationToken);
    }
}
