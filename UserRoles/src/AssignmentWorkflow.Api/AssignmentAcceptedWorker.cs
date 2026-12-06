using AssignmentWorkflow.Application;
using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Api;

/// <summary>Hosted background worker that dequeues acceptance events and invokes the application processor.</summary>
public sealed class AssignmentAcceptedWorker : BackgroundService
{
    private readonly IAssignmentEventQueue eventQueue;
    private readonly IServiceScopeFactory scopeFactory;
    private readonly ILogger<AssignmentAcceptedWorker> logger;

    /// <summary>Creates the background worker with its queue, scope factory, and logger.</summary>
    public AssignmentAcceptedWorker(
        IAssignmentEventQueue eventQueue,
        IServiceScopeFactory scopeFactory,
        ILogger<AssignmentAcceptedWorker> logger)
    {
        this.eventQueue = eventQueue;
        this.scopeFactory = scopeFactory;
        this.logger = logger;
    }

    /// <summary>Continuously consumes queued acceptance events until host shutdown.</summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Background event processing worker started.");

        try
        {
            await foreach (var acceptedEvent in eventQueue.DequeueAllAsync(stoppingToken))
            {
                try
                {
                    logger.LogInformation(
                        "Dequeued AssignmentAcceptedEvent for student {StudentId} and assignment {AssignmentId}.",
                        acceptedEvent.StudentId,
                        acceptedEvent.AssignmentId);

                    await using var scope = scopeFactory.CreateAsyncScope();
                    var processor = scope.ServiceProvider.GetRequiredService<AssignmentAcceptedEventProcessor>();
                    var notification = await processor.ProcessAsync(acceptedEvent, stoppingToken);

                    logger.LogInformation(
                        "Processed AssignmentAcceptedEvent; created notification {NotificationId} for student {StudentId}.",
                        notification.NotificationId,
                        notification.RecipientUserId);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(
                        exception,
                        "Failed to process AssignmentAcceptedEvent for student {StudentId} and assignment {AssignmentId}.",
                        acceptedEvent.StudentId,
                        acceptedEvent.AssignmentId);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("Background event processing worker stopping gracefully.");
        }
    }
}
