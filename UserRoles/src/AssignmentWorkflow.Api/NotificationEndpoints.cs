using AssignmentWorkflow.Application;
using AssignmentWorkflow.Contracts;

namespace AssignmentWorkflow.Api;

/// <summary>Exposes read-only endpoints for asynchronously generated notifications.</summary>
public sealed class NotificationEndpoints
{
    private readonly NotificationQueryService queryService;
    private readonly ILogger<NotificationEndpoints> logger;

    /// <summary>Creates the endpoint handler using constructor injection.</summary>
    public NotificationEndpoints(
        NotificationQueryService queryService,
        ILogger<NotificationEndpoints> logger)
    {
        this.queryService = queryService;
        this.logger = logger;
    }

    /// <summary>Returns notifications generated for the specified user.</summary>
    public async Task<IResult> ListByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        try
        {
            var notifications = await queryService.GetForUserAsync(userId, cancellationToken);
            logger.LogInformation("Retrieved {Count} notifications for user {UserId}.", notifications.Count, userId);

            var response = notifications
                .Select(notification => new NotificationResponse(
                    notification.NotificationId,
                    notification.RecipientUserId,
                    notification.AssignmentId,
                    notification.Message,
                    notification.CreatedAtUtc))
                .ToArray();

            return Results.Ok(response);
        }
        catch (ArgumentException exception)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["userId"] = [exception.Message]
            });
        }
    }
}
