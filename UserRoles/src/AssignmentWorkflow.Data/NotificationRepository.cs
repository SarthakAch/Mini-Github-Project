using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;

namespace AssignmentWorkflow.Data;

/// <summary>Persists and queries notifications using the shared database context.</summary>
public sealed class NotificationRepository : INotificationRepository
{
    private readonly AssignmentDbContext context;

    /// <summary>Creates the repository with a scoped database context.</summary>
    public NotificationRepository(AssignmentDbContext context)
    {
        this.context = context;
    }

    /// <summary>Adds and saves a notification record.</summary>
    public async Task AddAsync(Notification notification, CancellationToken cancellationToken)
    {
        context.Notifications.Add(notification);
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Returns notifications for the recipient ordered newest first without change tracking.</summary>
    public async Task<IReadOnlyList<Notification>> ListByRecipientAsync(
        Guid recipientUserId,
        CancellationToken cancellationToken)
    {
        var items = await context.Notifications
            .AsNoTracking()
            .Where(notification => notification.RecipientUserId == recipientUserId)
            .ToListAsync(cancellationToken);

        return items
            .OrderByDescending(notification => notification.CreatedAtUtc)
            .ToList();
    }
}
