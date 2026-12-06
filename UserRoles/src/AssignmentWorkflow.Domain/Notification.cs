namespace AssignmentWorkflow.Domain;

/// <summary>A persisted notification generated asynchronously after an assignment workflow event.</summary>
public sealed class Notification
{
    /// <summary>The maximum number of characters allowed in a notification message.</summary>
    public const int MaximumMessageLength = 500;

    // Required by EF Core when materializing a stored notification.
    private Notification() { }

    /// <summary>Creates a notification for a user regarding an assignment.</summary>
    /// <param name="recipientUserId">The user receiving the notification.</param>
    /// <param name="assignmentId">The related assignment identifier.</param>
    /// <param name="message">The notification message text.</param>
    /// <param name="createdAtUtc">The UTC timestamp when the notification was created.</param>
    /// <exception cref="ArgumentException">Any identifier is empty or the message is blank or too long.</exception>
    public Notification(Guid recipientUserId, Guid assignmentId, string message, DateTimeOffset createdAtUtc)
    {
        if (recipientUserId == Guid.Empty)
        {
            throw new ArgumentException("A recipient user identifier is required.", nameof(recipientUserId));
        }

        if (assignmentId == Guid.Empty)
        {
            throw new ArgumentException("An assignment identifier is required.", nameof(assignmentId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        var trimmed = message.Trim();
        if (trimmed.Length > MaximumMessageLength)
        {
            throw new ArgumentException(
                $"Message must be at most {MaximumMessageLength} characters.",
                nameof(message));
        }

        NotificationId = Guid.NewGuid();
        RecipientUserId = recipientUserId;
        AssignmentId = assignmentId;
        Message = trimmed;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>The unique notification identifier.</summary>
    public Guid NotificationId { get; private set; }

    /// <summary>The identifier of the user who receives this notification.</summary>
    public Guid RecipientUserId { get; private set; }

    /// <summary>The identifier of the assignment associated with this notification.</summary>
    public Guid AssignmentId { get; private set; }

    /// <summary>The human-readable notification message.</summary>
    public string Message { get; private set; } = string.Empty;

    /// <summary>The UTC timestamp when the notification was generated.</summary>
    public DateTimeOffset CreatedAtUtc { get; private set; }
}
