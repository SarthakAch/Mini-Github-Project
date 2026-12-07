using AssignmentWorkflow.Application;
using AssignmentWorkflow.Domain;
using Xunit;

namespace AssignmentWorkflow.Tests;

public sealed class SubmissionServiceTests
{
    private static readonly DateOnly DueDate = new(2026, 12, 10);
    private static readonly DateOnly Today = new(2026, 12, 6);

    [Fact]
    public async Task SubmitAsync_MultipleSubmissions_RetainsLatestTimestampAndLogsHistory()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var student = new User("Sarthak", UserRole.Student);
        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero));
        var assignment = new Assignment(instructor, "Lab 1", "Details", DueDate, Today, clock.GetUtcNow());
        var submissionRepo = new InMemorySubmissionRepository();
        var historyRepo = new InMemorySubmissionHistoryRepository();
        var service = new SubmissionService(
            submissionRepo,
            historyRepo,
            new InMemoryUserRepository(instructor, student),
            new InMemoryAssignmentRepository(assignment),
            clock);

        var first = await service.SubmitAsync(
            student.UserId,
            assignment.AssignmentId,
            "https://localhost/repos/lab-1-v1",
            CancellationToken.None);

        clock.SetUtcNow(new DateTimeOffset(2026, 12, 12, 14, 30, 0, TimeSpan.Zero));
        var second = await service.SubmitAsync(
            student.UserId,
            assignment.AssignmentId,
            "https://localhost/repos/lab-1-v2",
            CancellationToken.None);

        var latest = await service.GetLatestAsync(student.UserId, assignment.AssignmentId, CancellationToken.None);

        Assert.Equal(2, submissionRepo.Items.Count);
        Assert.Equal(2, historyRepo.Items.Count);
        Assert.Equal(SubmissionHistoryEntry.SubmittedAction, historyRepo.Items[0].Action);
        Assert.Equal(SubmissionHistoryEntry.ResubmittedAction, historyRepo.Items[1].Action);
        Assert.False(first.Submission.IsLate);
        Assert.True(second.Submission.IsLate);
        Assert.NotNull(latest);
        Assert.Equal(second.Submission.SubmissionId, latest.Submission.SubmissionId);
        Assert.Equal(new DateTimeOffset(2026, 12, 12, 14, 30, 0, TimeSpan.Zero), latest.Submission.SubmittedAtUtc);
        Assert.Equal(DueDate, latest.AssignmentDueDate);
    }

    [Fact]
    public async Task SubmitAsync_UnknownStudentOrAssignment_ThrowsKeyNotFoundException()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var student = new User("Sarthak", UserRole.Student);
        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero));
        var assignment = new Assignment(instructor, "Lab 1", "Details", DueDate, Today, clock.GetUtcNow());
        var service = new SubmissionService(
            new InMemorySubmissionRepository(),
            new InMemorySubmissionHistoryRepository(),
            new InMemoryUserRepository(instructor, student),
            new InMemoryAssignmentRepository(assignment),
            clock);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.SubmitAsync(Guid.NewGuid(), assignment.AssignmentId, "https://localhost/repos/a", CancellationToken.None));
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.SubmitAsync(student.UserId, Guid.NewGuid(), "https://localhost/repos/a", CancellationToken.None));
    }

    private sealed class MutableTimeProvider(DateTimeOffset initial) : TimeProvider
    {
        private DateTimeOffset current = initial;
        public void SetUtcNow(DateTimeOffset value) => current = value;
        public override DateTimeOffset GetUtcNow() => current;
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

    private sealed class InMemorySubmissionRepository : ISubmissionRepository
    {
        public List<Submission> Items { get; } = [];
        public Task AddAsync(Submission submission, CancellationToken cancellationToken) { Items.Add(submission); return Task.CompletedTask; }
        public Task<Submission?> FindAsync(Guid submissionId, CancellationToken cancellationToken) =>
            Task.FromResult(Items.SingleOrDefault(s => s.SubmissionId == submissionId));
        public Task<Submission?> FindLatestAsync(Guid studentId, Guid assignmentId, CancellationToken cancellationToken) =>
            Task.FromResult(Items
                .Where(s => s.StudentId == studentId && s.AssignmentId == assignmentId)
                .OrderByDescending(s => s.SubmittedAtUtc)
                .FirstOrDefault());
        public Task<IReadOnlyList<Submission>> ListByStudentAndAssignmentAsync(
            Guid studentId, Guid assignmentId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Submission>>(Items
                .Where(s => s.StudentId == studentId && s.AssignmentId == assignmentId)
                .OrderByDescending(s => s.SubmittedAtUtc)
                .ToList());
        public Task<IReadOnlyList<Submission>> ListByAssignmentAsync(Guid assignmentId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Submission>>(Items
                .Where(s => s.AssignmentId == assignmentId)
                .OrderByDescending(s => s.SubmittedAtUtc)
                .ToList());
        public Task UpdateAsync(Submission submission, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemorySubmissionHistoryRepository : ISubmissionHistoryRepository
    {
        public List<SubmissionHistoryEntry> Items { get; } = [];
        public Task AddAsync(SubmissionHistoryEntry entry, CancellationToken cancellationToken) { Items.Add(entry); return Task.CompletedTask; }
        public Task<IReadOnlyList<SubmissionHistoryEntry>> ListBySubmissionAsync(Guid submissionId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<SubmissionHistoryEntry>>(Items
                .Where(e => e.SubmissionId == submissionId)
                .OrderBy(e => e.OccurredAtUtc)
                .ToList());
        public Task<IReadOnlyList<SubmissionHistoryEntry>> ListByAssignmentAsync(Guid assignmentId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<SubmissionHistoryEntry>>(Items
                .Where(e => e.AssignmentId == assignmentId)
                .OrderBy(e => e.OccurredAtUtc)
                .ToList());
    }
}
