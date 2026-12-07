using AssignmentWorkflow.Application;
using AssignmentWorkflow.Domain;
using Xunit;

namespace AssignmentWorkflow.Tests;

public sealed class AssignmentAcceptanceServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 6);
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 12, 6, 16, 30, 0, TimeSpan.Zero);

    [Fact]
    public async Task AcceptAsync_ValidStudentAndAssignment_PersistsRepositoryRecordAndEnqueuesEvent()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var student = new User("Sarthak Acharya", UserRole.Student);
        var assignment = new Assignment(instructor, "Lab 1", "Details", Today.AddDays(5), Today, FixedUtcNow);
        var store = new InMemoryStudentRepositoryStore();
        var queue = new RecordingAssignmentEventQueue();
        var service = new AssignmentAcceptanceService(
            store,
            new InMemoryUserRepository(instructor, student),
            new InMemoryAssignmentRepository(assignment),
            queue,
            new FixedTimeProvider(FixedUtcNow));

        var record = await service.AcceptAsync(student.UserId, assignment.AssignmentId, CancellationToken.None);

        Assert.Single(store.Items);
        Assert.Equal(record.StudentRepositoryId, store.Items[0].StudentRepositoryId);
        Assert.Equal(student.UserId, record.StudentId);
        Assert.Equal(assignment.AssignmentId, record.AssignmentId);

        var queuedEvent = Assert.Single(queue.Events);
        Assert.Equal(record.StudentRepositoryId, queuedEvent.StudentRepositoryId);
        Assert.Equal(student.UserId, queuedEvent.StudentId);
        Assert.Equal(assignment.AssignmentId, queuedEvent.AssignmentId);
    }

    [Fact]
    public async Task AcceptAsync_EmptyIdentifiers_ThrowsArgumentException()
    {
        var service = new AssignmentAcceptanceService(
            new InMemoryStudentRepositoryStore(),
            new InMemoryUserRepository(),
            new InMemoryAssignmentRepository(),
            new RecordingAssignmentEventQueue(),
            new FixedTimeProvider(FixedUtcNow));

        var studentEx = await Assert.ThrowsAsync<ArgumentException>(() =>
            service.AcceptAsync(Guid.Empty, Guid.NewGuid(), CancellationToken.None));
        var assignmentEx = await Assert.ThrowsAsync<ArgumentException>(() =>
            service.AcceptAsync(Guid.NewGuid(), Guid.Empty, CancellationToken.None));

        Assert.Equal("studentId", studentEx.ParamName);
        Assert.Equal("assignmentId", assignmentEx.ParamName);
    }

    [Fact]
    public async Task AcceptAsync_UnknownStudentOrAssignment_ThrowsKeyNotFoundException()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var student = new User("Sarthak", UserRole.Student);
        var assignment = new Assignment(instructor, "Lab 1", "Details", Today.AddDays(5), Today, FixedUtcNow);
        var service = new AssignmentAcceptanceService(
            new InMemoryStudentRepositoryStore(),
            new InMemoryUserRepository(instructor, student),
            new InMemoryAssignmentRepository(assignment),
            new RecordingAssignmentEventQueue(),
            new FixedTimeProvider(FixedUtcNow));

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.AcceptAsync(Guid.NewGuid(), assignment.AssignmentId, CancellationToken.None));
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.AcceptAsync(student.UserId, Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task AcceptAsync_InstructorAttemptingToAccept_ThrowsUnauthorizedAccessException()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var assignment = new Assignment(instructor, "Lab 1", "Details", Today.AddDays(5), Today, FixedUtcNow);
        var store = new InMemoryStudentRepositoryStore();
        var queue = new RecordingAssignmentEventQueue();
        var service = new AssignmentAcceptanceService(
            store,
            new InMemoryUserRepository(instructor),
            new InMemoryAssignmentRepository(assignment),
            queue,
            new FixedTimeProvider(FixedUtcNow));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.AcceptAsync(instructor.UserId, assignment.AssignmentId, CancellationToken.None));

        Assert.Empty(store.Items);
        Assert.Empty(queue.Events);
    }

    [Fact]
    public async Task AcceptAsync_AlreadyAccepted_ThrowsDuplicateExceptionWithoutSecondRecordOrEvent()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var student = new User("Sarthak Acharya", UserRole.Student);
        var assignment = new Assignment(instructor, "Lab 1", "Details", Today.AddDays(5), Today, FixedUtcNow);
        var store = new InMemoryStudentRepositoryStore();
        var queue = new RecordingAssignmentEventQueue();
        var service = new AssignmentAcceptanceService(
            store,
            new InMemoryUserRepository(instructor, student),
            new InMemoryAssignmentRepository(assignment),
            queue,
            new FixedTimeProvider(FixedUtcNow));

        await service.AcceptAsync(student.UserId, assignment.AssignmentId, CancellationToken.None);

        var exception = await Assert.ThrowsAsync<DuplicateAssignmentAcceptanceException>(() =>
            service.AcceptAsync(student.UserId, assignment.AssignmentId, CancellationToken.None));

        Assert.Equal(student.UserId, exception.StudentId);
        Assert.Equal(assignment.AssignmentId, exception.AssignmentId);
        Assert.Single(store.Items);
        Assert.Single(queue.Events);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class RecordingAssignmentEventQueue : IAssignmentEventQueue
    {
        public List<AssignmentAcceptedEvent> Events { get; } = [];

        public ValueTask EnqueueAsync(AssignmentAcceptedEvent acceptedEvent, CancellationToken cancellationToken)
        {
            Events.Add(acceptedEvent);
            return ValueTask.CompletedTask;
        }

        public async IAsyncEnumerable<AssignmentAcceptedEvent> DequeueAllAsync(
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            foreach (var item in Events)
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return item;
                await Task.Yield();
            }
        }
    }

    private sealed class InMemoryUserRepository(params User[] seededUsers) : IUserRepository
    {
        private readonly List<User> users = [.. seededUsers];
        public Task AddAsync(User user, CancellationToken cancellationToken) { users.Add(user); return Task.CompletedTask; }
        public Task<User?> FindAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(users.SingleOrDefault(u => u.UserId == userId));
        public Task<IReadOnlyList<User>> ListAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<User>>([.. users]);
    }

    private sealed class InMemoryAssignmentRepository(params Assignment[] seeded) : IAssignmentRepository
    {
        private readonly List<Assignment> items = [.. seeded];
        public Task AddAsync(Assignment assignment, CancellationToken cancellationToken) { items.Add(assignment); return Task.CompletedTask; }
        public Task<Assignment?> FindAsync(Guid assignmentId, CancellationToken cancellationToken) =>
            Task.FromResult(items.SingleOrDefault(a => a.AssignmentId == assignmentId));
        public Task<IReadOnlyList<Assignment>> ListAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Assignment>>([.. items]);
    }

    private sealed class InMemoryStudentRepositoryStore : IStudentRepositoryStore
    {
        public List<StudentRepository> Items { get; } = [];
        public Task AddAsync(StudentRepository repository, CancellationToken cancellationToken) { Items.Add(repository); return Task.CompletedTask; }
        public Task<StudentRepository?> FindAsync(Guid studentRepositoryId, CancellationToken cancellationToken) =>
            Task.FromResult(Items.SingleOrDefault(r => r.StudentRepositoryId == studentRepositoryId));
        public Task<bool> ExistsAsync(Guid studentId, Guid assignmentId, CancellationToken cancellationToken) =>
            Task.FromResult(Items.Any(r => r.StudentId == studentId && r.AssignmentId == assignmentId));
    }
}
