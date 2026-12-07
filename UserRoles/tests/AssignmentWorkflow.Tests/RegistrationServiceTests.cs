using AssignmentWorkflow.Application;
using AssignmentWorkflow.Domain;
using Xunit;

namespace AssignmentWorkflow.Tests;

public sealed class RegistrationServiceTests
{
    [Fact]
    public async Task StorageFailureIsPropagatedInsteadOfConfirmingCreation()
    {
        var service = new UserRegistrationService(new FailingRepository());
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.RegisterAsync("Test", UserRole.Student, CancellationToken.None));
    }

    [Fact]
    public async Task CancelledRequestDoesNotAttemptPersistence()
    {
        var repository = new FailingRepository();
        var service = new UserRegistrationService(repository);
        using var source = new CancellationTokenSource();
        source.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(() => service.RegisterAsync("Test", UserRole.Student, source.Token));
        Assert.False(repository.Called);
    }

    [Fact]
    public async Task UndefinedRoleDoesNotAttemptPersistence()
    {
        var repository = new FailingRepository();
        var service = new UserRegistrationService(repository);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.RegisterAsync("Test", (UserRole)99, CancellationToken.None));
        Assert.False(repository.Called);
    }

    private sealed class FailingRepository : IUserRepository
    {
        internal bool Called { get; private set; }
        public Task AddAsync(User user, CancellationToken cancellationToken)
        {
            Called = true;
            throw new InvalidOperationException("Simulated storage failure.");
        }
        public Task<User?> FindAsync(Guid userId, CancellationToken cancellationToken)
        {
            return Task.FromResult<User?>(null);
        }
        public Task<IReadOnlyList<User>> ListAllAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<User>>([]);
        }
    }
}
