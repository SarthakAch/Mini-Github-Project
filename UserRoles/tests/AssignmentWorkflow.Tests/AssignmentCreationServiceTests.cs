using AssignmentWorkflow.Application;
using AssignmentWorkflow.Domain;
using Xunit;

namespace AssignmentWorkflow.Tests;

public sealed class AssignmentCreationServiceTests
{
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 12, 6, 16, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task CreateAsync_ValidRequest_PersistsAndReturnsAssignment()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var userRepo = new InMemoryUserRepository(instructor);
        var assignmentRepo = new InMemoryAssignmentRepository();
        var service = new AssignmentCreationService(assignmentRepo, userRepo, new FixedTimeProvider(FixedUtcNow));

        var created = await service.CreateAsync(
            instructor.UserId,
            "Architecture Essay",
            "Compare layered and clean architecture.",
            new DateOnly(2026, 12, 15),
            CancellationToken.None);

        Assert.Single(assignmentRepo.Items);
        Assert.Equal(created.AssignmentId, assignmentRepo.Items[0].AssignmentId);
    }

    [Fact]
    public async Task CreateAsync_MissingDueDate_ThrowsArgumentExceptionWithoutPersisting()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var assignmentRepo = new InMemoryAssignmentRepository();
        var service = new AssignmentCreationService(
            assignmentRepo,
            new InMemoryUserRepository(instructor),
            new FixedTimeProvider(FixedUtcNow));

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateAsync(instructor.UserId, "Lab 1", "Details", null, CancellationToken.None));

        Assert.Equal("dueDate", exception.ParamName);
        Assert.Empty(assignmentRepo.Items);
    }

    [Fact]
    public async Task CreateAsync_UnknownInstructor_ThrowsKeyNotFoundException()
    {
        var assignmentRepo = new InMemoryAssignmentRepository();
        var service = new AssignmentCreationService(
            assignmentRepo,
            new InMemoryUserRepository(),
            new FixedTimeProvider(FixedUtcNow));

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.CreateAsync(Guid.NewGuid(), "Lab 1", "Details", new DateOnly(2026, 12, 10), CancellationToken.None));

        Assert.Empty(assignmentRepo.Items);
    }

    [Fact]
    public async Task CreateAsync_StudentUser_ThrowsUnauthorizedAccessException()
    {
        var student = new User("Sarthak", UserRole.Student);
        var assignmentRepo = new InMemoryAssignmentRepository();
        var service = new AssignmentCreationService(
            assignmentRepo,
            new InMemoryUserRepository(student),
            new FixedTimeProvider(FixedUtcNow));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.CreateAsync(student.UserId, "Lab 1", "Details", new DateOnly(2026, 12, 10), CancellationToken.None));

        Assert.Empty(assignmentRepo.Items);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class InMemoryUserRepository(params User[] seededUsers) : IUserRepository
    {
        private readonly List<User> users = [.. seededUsers];

        public Task AddAsync(User user, CancellationToken cancellationToken)
        {
            users.Add(user);
            return Task.CompletedTask;
        }

        public Task<User?> FindAsync(Guid userId, CancellationToken cancellationToken)
        {
            return Task.FromResult(users.SingleOrDefault(user => user.UserId == userId));
        }

        public Task<IReadOnlyList<User>> ListAllAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<User> snapshot = [.. users];
            return Task.FromResult(snapshot);
        }
    }

    private sealed class InMemoryAssignmentRepository : IAssignmentRepository
    {
        public List<Assignment> Items { get; } = [];

        public Task AddAsync(Assignment assignment, CancellationToken cancellationToken)
        {
            Items.Add(assignment);
            return Task.CompletedTask;
        }

        public Task<Assignment?> FindAsync(Guid assignmentId, CancellationToken cancellationToken)
        {
            return Task.FromResult(Items.SingleOrDefault(a => a.AssignmentId == assignmentId));
        }

        public Task<IReadOnlyList<Assignment>> ListAllAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<Assignment> snapshot = [.. Items];
            return Task.FromResult(snapshot);
        }
    }
}
