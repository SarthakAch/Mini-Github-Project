using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Application;

/// <summary>Processes dequeued assignment acceptance events by persisting student notifications.</summary>
public sealed class AssignmentAcceptedEventProcessor
{
    private readonly INotificationRepository notificationRepository;
    private readonly TimeProvider timeProvider;

    /// <summary>Creates the processor with its notification repository and clock abstraction.</summary>
    public AssignmentAcceptedEventProcessor(
        INotificationRepository notificationRepository,
        TimeProvider timeProvider)
    {
        this.notificationRepository = notificationRepository;
        this.timeProvider = timeProvider;
    }

    /// <summary>Executes the asynchronous business logic for a dequeued assignment acceptance event.</summary>
    public async Task<Notification> ProcessAsync(
        AssignmentAcceptedEvent acceptedEvent,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(acceptedEvent);
        cancellationToken.ThrowIfCancellationRequested();

        var message = $"Assignment accepted: repository '{acceptedEvent.RepositoryName}' is ready.";
        var notification = new Notification(
            acceptedEvent.StudentId,
            acceptedEvent.AssignmentId,
            message,
            timeProvider.GetUtcNow());

        await notificationRepository.AddAsync(notification, cancellationToken);
        return notification;
    }
}
