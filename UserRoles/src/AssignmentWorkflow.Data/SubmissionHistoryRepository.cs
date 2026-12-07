using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;

namespace AssignmentWorkflow.Data;

/// <summary>Persists and queries chronological submission history entries.</summary>
public sealed class SubmissionHistoryRepository : ISubmissionHistoryRepository
{
    private readonly AssignmentDbContext context;

    /// <summary>Creates the repository with a scoped database context.</summary>
    public SubmissionHistoryRepository(AssignmentDbContext context)
    {
        this.context = context;
    }

    /// <summary>Adds and saves a new history entry.</summary>
    public async Task AddAsync(SubmissionHistoryEntry entry, CancellationToken cancellationToken)
    {
        context.SubmissionHistoryEntries.Add(entry);
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Returns all history entries for a submission in chronological order.</summary>
    public async Task<IReadOnlyList<SubmissionHistoryEntry>> ListBySubmissionAsync(
        Guid submissionId,
        CancellationToken cancellationToken)
    {
        var items = await context.SubmissionHistoryEntries
            .AsNoTracking()
            .Where(entry => entry.SubmissionId == submissionId)
            .ToListAsync(cancellationToken);

        return items
            .OrderBy(entry => entry.OccurredAtUtc)
            .ToList();
    }

    /// <summary>Returns all history entries for an assignment in chronological order.</summary>
    public async Task<IReadOnlyList<SubmissionHistoryEntry>> ListByAssignmentAsync(
        Guid assignmentId,
        CancellationToken cancellationToken)
    {
        var items = await context.SubmissionHistoryEntries
            .AsNoTracking()
            .Where(entry => entry.AssignmentId == assignmentId)
            .ToListAsync(cancellationToken);

        return items
            .OrderBy(entry => entry.OccurredAtUtc)
            .ToList();
    }
}
