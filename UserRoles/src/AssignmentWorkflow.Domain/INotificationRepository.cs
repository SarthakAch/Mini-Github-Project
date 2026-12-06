namespace AssignmentWorkflow.Domain;

/// <summary>Persistence operations for asynchronously generated notifications.</summary>
public interface INotificationRepository
{
    /// <summary>Persists a new notification record.</summary>
    Task AddAsync(Notification notification, CancellationToken cancellationToken);

    /// <summary>Lists all notifications for a specific user ordered newest first.</summary>
    Task<IReadOnlyList<Notification>> ListByRecipientAsync(Guid recipientUserId, CancellationToken cancellationToken);
}
