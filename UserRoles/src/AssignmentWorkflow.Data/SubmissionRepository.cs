using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;

namespace AssignmentWorkflow.Data;

/// <summary>Persists and queries student submissions using the shared database context.</summary>
public sealed class SubmissionRepository : ISubmissionRepository
{
    private readonly AssignmentDbContext context;

    /// <summary>Creates the repository with a scoped database context.</summary>
    public SubmissionRepository(AssignmentDbContext context)
    {
        this.context = context;
    }

    /// <summary>Adds and saves a new immutable submission record.</summary>
    public async Task AddAsync(Submission submission, CancellationToken cancellationToken)
    {
        context.Submissions.Add(submission);
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Reads a submission by identifier without change tracking.</summary>
    public Task<Submission?> FindAsync(Guid submissionId, CancellationToken cancellationToken)
    {
        return context.Submissions
            .AsNoTracking()
            .SingleOrDefaultAsync(submission => submission.SubmissionId == submissionId, cancellationToken);
    }

    /// <summary>Finds the most recent submission for a student and assignment.</summary>
    public async Task<Submission?> FindLatestAsync(
        Guid studentId,
        Guid assignmentId,
        CancellationToken cancellationToken)
    {
        var items = await ListByStudentAndAssignmentAsync(studentId, assignmentId, cancellationToken);
        return items.FirstOrDefault();
    }

    /// <summary>Lists all submissions for a student and assignment ordered newest first.</summary>
    public async Task<IReadOnlyList<Submission>> ListByStudentAndAssignmentAsync(
        Guid studentId,
        Guid assignmentId,
        CancellationToken cancellationToken)
    {
        var items = await context.Submissions
            .AsNoTracking()
            .Where(submission => submission.StudentId == studentId && submission.AssignmentId == assignmentId)
            .ToListAsync(cancellationToken);

        return items
            .OrderByDescending(submission => submission.SubmittedAtUtc)
            .ToList();
    }

    /// <summary>Lists all submissions for an assignment ordered newest first.</summary>
    public async Task<IReadOnlyList<Submission>> ListByAssignmentAsync(
        Guid assignmentId,
        CancellationToken cancellationToken)
    {
        var items = await context.Submissions
            .AsNoTracking()
            .Where(submission => submission.AssignmentId == assignmentId)
            .ToListAsync(cancellationToken);

        return items
            .OrderByDescending(submission => submission.SubmittedAtUtc)
            .ToList();
    }

    /// <summary>Persists review status updates without modifying the immutable submission timestamp.</summary>
    public async Task UpdateAsync(Submission submission, CancellationToken cancellationToken)
    {
        var entry = context.Submissions.Attach(submission);
        entry.Property(item => item.Status).IsModified = true;
        await context.SaveChangesAsync(cancellationToken);
    }
}
