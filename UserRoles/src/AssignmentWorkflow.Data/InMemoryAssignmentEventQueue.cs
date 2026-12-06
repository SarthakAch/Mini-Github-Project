using System.Threading.Channels;
using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Data;

/// <summary>In-memory channel-backed queue for decoupling acceptance requests from background processing.</summary>
public sealed class InMemoryAssignmentEventQueue : IAssignmentEventQueue
{
    private readonly Channel<AssignmentAcceptedEvent> channel = Channel.CreateUnbounded<AssignmentAcceptedEvent>(
        new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

    /// <summary>Places an accepted-assignment event onto the channel.</summary>
    public ValueTask EnqueueAsync(AssignmentAcceptedEvent acceptedEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(acceptedEvent);
        return channel.Writer.WriteAsync(acceptedEvent, cancellationToken);
    }

    /// <summary>Reads events asynchronously as they arrive until cancellation is requested.</summary>
    public IAsyncEnumerable<AssignmentAcceptedEvent> DequeueAllAsync(CancellationToken cancellationToken)
    {
        return channel.Reader.ReadAllAsync(cancellationToken);
    }
}
