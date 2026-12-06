using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Application;

/// <summary>Retrieves notifications generated for a user.</summary>
public sealed class NotificationQueryService
{
    private readonly INotificationRepository notificationRepository;

    /// <summary>Creates the query service with its repository contract.</summary>
    public NotificationQueryService(INotificationRepository notificationRepository)
    {
        this.notificationRepository = notificationRepository;
    }

    /// <summary>Lists notifications for the specified recipient user.</summary>
    /// <exception cref="ArgumentException">The user identifier is empty.</exception>
    public Task<IReadOnlyList<Notification>> GetForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("A user identifier is required.", nameof(userId));
        }

        return notificationRepository.ListByRecipientAsync(userId, cancellationToken);
    }
}
