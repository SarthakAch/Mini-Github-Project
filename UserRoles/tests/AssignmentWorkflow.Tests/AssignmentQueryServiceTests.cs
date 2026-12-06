using AssignmentWorkflow.Application;
using AssignmentWorkflow.Domain;
using Xunit;

namespace AssignmentWorkflow.Tests;

public sealed class AssignmentQueryServiceTests
{
    [Fact]
    public async Task GetAvailableAsync_NoAssignments_ReturnsEmptyList()
    {
        var repository = new InMemoryAssignmentRepository();
        var service = new AssignmentQueryService(repository);

        var result = await service.GetAvailableAsync(CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetAvailableAsync_AssignmentsExist_ReturnsAllWithNameDescriptionAndDueDate()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var today = new DateOnly(2026, 12, 6);
        var nowUtc = new DateTimeOffset(2026, 12, 6, 16, 0, 0, TimeSpan.Zero);
        var first = new Assignment(instructor, "Lab 1", "First lab", today.AddDays(2), today, nowUtc);
        var second = new Assignment(instructor, "Lab 2", "Second lab", today.AddDays(5), today, nowUtc);
        var service = new AssignmentQueryService(new InMemoryAssignmentRepository(first, second));

        var result = await service.GetAvailableAsync(CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.Equal("Lab 1", result[0].Name);
        Assert.Equal("First lab", result[0].Description);
        Assert.Equal(today.AddDays(2), result[0].DueDate);
        Assert.Equal("Lab 2", result[1].Name);
    }

    private sealed class InMemoryAssignmentRepository(params Assignment[] seeded) : IAssignmentRepository
    {
        private readonly List<Assignment> items = [.. seeded];

        public Task AddAsync(Assignment assignment, CancellationToken cancellationToken)
        {
            items.Add(assignment);
            return Task.CompletedTask;
        }

        public Task<Assignment?> FindAsync(Guid assignmentId, CancellationToken cancellationToken)
        {
            return Task.FromResult(items.SingleOrDefault(a => a.AssignmentId == assignmentId));
        }

        public Task<IReadOnlyList<Assignment>> ListAllAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<Assignment> snapshot = [.. items];
            return Task.FromResult(snapshot);
        }
    }
}
