using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AssignmentWorkflow.Application;
using AssignmentWorkflow.Contracts;
using AssignmentWorkflow.Data;
using AssignmentWorkflow.Domain;
using Xunit;

namespace AssignmentWorkflow.Tests;

public sealed class BackgroundProcessingTests
{
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 12, 6, 17, 15, 0, TimeSpan.Zero);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter<UserRole>(allowIntegerValues: false) }
    };

    [Fact]
    public async Task InMemoryQueue_EnqueuesAndDequeuesEventsInOrder()
    {
        var queue = new InMemoryAssignmentEventQueue();
        var first = new AssignmentAcceptedEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "repo-1", FixedUtcNow);
        var second = new AssignmentAcceptedEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "repo-2", FixedUtcNow);

        await queue.EnqueueAsync(first, CancellationToken.None);
        await queue.EnqueueAsync(second, CancellationToken.None);

        var received = new List<AssignmentAcceptedEvent>();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        await foreach (var item in queue.DequeueAllAsync(cts.Token))
        {
            received.Add(item);
            if (received.Count == 2)
            {
                break;
            }
        }

        Assert.Equal([first, second], received);
    }

    [Fact]
    public async Task EventProcessor_ProcessesDequeuedEventAndPersistsNotification()
    {
        var repository = new InMemoryNotificationRepository();
        var processor = new AssignmentAcceptedEventProcessor(repository, new FixedTimeProvider(FixedUtcNow));
        var acceptedEvent = new AssignmentAcceptedEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "clean-architecture-lab-sarthak",
            FixedUtcNow);

        var notification = await processor.ProcessAsync(acceptedEvent, CancellationToken.None);

        Assert.Single(repository.Items);
        Assert.Equal(acceptedEvent.StudentId, notification.RecipientUserId);
        Assert.Equal(acceptedEvent.AssignmentId, notification.AssignmentId);
        Assert.Contains("clean-architecture-lab-sarthak", notification.Message);
    }

    [Fact]
    public void Notification_InvalidArguments_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Notification(Guid.Empty, Guid.NewGuid(), "Valid", FixedUtcNow));
        Assert.Throws<ArgumentException>(() => new Notification(Guid.NewGuid(), Guid.Empty, "Valid", FixedUtcNow));
        Assert.Throws<ArgumentException>(() => new Notification(Guid.NewGuid(), Guid.NewGuid(), "   ", FixedUtcNow));
    }

    [Fact]
    public async Task PostAcceptance_TriggersBackgroundWorkerToCreatePersistedNotification()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var instructorId = await CreateUserAsync(client, "Dr. Ada", UserRole.Instructor);
        var studentId = await CreateUserAsync(client, "Sarthak Acharya", UserRole.Student);
        var assignmentId = await CreateAssignmentAsync(client, instructorId, "Async Worker Lab");

        var acceptResponse = await client.PostAsJsonAsync(
            "/api/acceptances",
            new AcceptAssignmentRequest(studentId, assignmentId),
            JsonOptions);
        Assert.Equal(HttpStatusCode.Created, acceptResponse.StatusCode);

        List<NotificationResponse> notifications = [];
        var deadline = DateTime.UtcNow.AddSeconds(3);
        while (DateTime.UtcNow < deadline)
        {
            var response = await client.GetAsync($"/api/notifications/{studentId}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            notifications = await response.Content.ReadFromJsonAsync<List<NotificationResponse>>(JsonOptions) ?? [];
            if (notifications.Count > 0)
            {
                break;
            }

            await Task.Delay(50);
        }

        var notification = Assert.Single(notifications);
        Assert.Equal(studentId, notification.RecipientUserId);
        Assert.Equal(assignmentId, notification.AssignmentId);
        Assert.Contains("async-worker-lab-sarthak-acharya", notification.Message);
    }

    private static async Task<Guid> CreateUserAsync(HttpClient client, string name, UserRole role)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/users")
        {
            Content = JsonContent.Create(new CreateUserRequest(name, role), options: JsonOptions)
        };
        request.Headers.Add("X-Registration-Key", RegistrationApiFactory.TestKey);

        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var user = await response.Content.ReadFromJsonAsync<UserResponse>(JsonOptions);
        return user!.UserId;
    }

    private static async Task<Guid> CreateAssignmentAsync(HttpClient client, Guid instructorId, string name)
    {
        var dueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5));
        var response = await client.PostAsJsonAsync(
            "/api/assignments",
            new CreateAssignmentRequest(instructorId, name, "Async worker test.", dueDate),
            JsonOptions);
        response.EnsureSuccessStatusCode();
        var assignment = await response.Content.ReadFromJsonAsync<AssignmentResponse>(JsonOptions);
        return assignment!.AssignmentId;
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class InMemoryNotificationRepository : INotificationRepository
    {
        public List<Notification> Items { get; } = [];

        public Task AddAsync(Notification notification, CancellationToken cancellationToken)
        {
            Items.Add(notification);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Notification>> ListByRecipientAsync(
            Guid recipientUserId,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<Notification> matches = Items
                .Where(n => n.RecipientUserId == recipientUserId)
                .OrderByDescending(n => n.CreatedAtUtc)
                .ToList();
            return Task.FromResult(matches);
        }
    }
}
