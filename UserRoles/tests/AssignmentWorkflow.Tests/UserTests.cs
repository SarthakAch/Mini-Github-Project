using AssignmentWorkflow.Domain;
using Xunit;

namespace AssignmentWorkflow.Tests;

public sealed class UserTests
{
    [Fact]
    public void RolesContainOnlyInstructorAndStudent()
    {
        Assert.Equal(new[] { UserRole.Instructor, UserRole.Student }, Enum.GetValues<UserRole>());
    }

    [Theory]
    [InlineData(UserRole.Instructor)]
    [InlineData(UserRole.Student)]
    public void CreationStoresChosenRoleAndTrimmedName(UserRole role)
    {
        var user = new User("  Sarthak  ", role);
        Assert.Equal("Sarthak", user.Name);
        Assert.Equal(role, user.Role);
        Assert.NotEqual(Guid.Empty, user.UserId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(3)]
    public void UndefinedRoleIsRejected(int role)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new User("Test", (UserRole)role));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingNameIsRejected(string? name)
    {
        Assert.ThrowsAny<ArgumentException>(() => new User(name!, UserRole.Student));
    }

    [Fact]
    public void NameLengthBoundaryIsEnforced()
    {
        Assert.Equal(User.MaximumNameLength, new User(new string('x', User.MaximumNameLength), UserRole.Student).Name.Length);
        Assert.Throws<ArgumentException>(() => new User(new string('x', User.MaximumNameLength + 1), UserRole.Student));
    }

    [Fact]
    public void TwoUsersHaveDifferentIdentifiers()
    {
        Assert.NotEqual(new User("A", UserRole.Student).UserId, new User("B", UserRole.Student).UserId);
    }
}
