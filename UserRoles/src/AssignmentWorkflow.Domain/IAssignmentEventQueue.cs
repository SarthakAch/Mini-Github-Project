namespace AssignmentWorkflow.Domain;

/// <summary>Queue abstraction decoupling event producers from background consumers.</summary>
public interface IAssignmentEventQueue
{
    /// <summary>Places an assignment accepted event onto the queue for asynchronous processing.</summary>
    ValueTask EnqueueAsync(AssignmentAcceptedEvent acceptedEvent, CancellationToken cancellationToken);

    /// <summary>Streams queued assignment accepted events as they become available.</summary>
    IAsyncEnumerable<AssignmentAcceptedEvent> DequeueAllAsync(CancellationToken cancellationToken);
}
