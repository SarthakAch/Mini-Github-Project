using AssignmentWorkflow.Domain;
using Xunit;

namespace AssignmentWorkflow.Tests;

public sealed class AssignmentTests
{
    private static readonly DateOnly Today = new(2026, 12, 6);
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 6, 16, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Constructor_ValidInstructorAndFields_CreatesTrimmedAssignment()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);

        var assignment = new Assignment(
            instructor,
            "  Clean Architecture Lab  ",
            "  Implement Story #5 with tests.  ",
            Today.AddDays(7),
            Today,
            NowUtc);

        Assert.NotEqual(Guid.Empty, assignment.AssignmentId);
        Assert.Equal(instructor.UserId, assignment.InstructorId);
        Assert.Equal("Clean Architecture Lab", assignment.Name);
        Assert.Equal("Implement Story #5 with tests.", assignment.Description);
        Assert.Equal(Today.AddDays(7), assignment.DueDate);
        Assert.Equal(NowUtc, assignment.CreatedAtUtc);
    }

    [Fact]
    public void Constructor_DueDateIsToday_IsAllowed()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);

        var assignment = new Assignment(instructor, "Lab 1", "Complete today.", Today, Today, NowUtc);

        Assert.Equal(Today, assignment.DueDate);
    }

    [Fact]
    public void Constructor_StudentUser_ThrowsUnauthorizedAccessException()
    {
        var student = new User("Sarthak", UserRole.Student);

        Assert.Throws<UnauthorizedAccessException>(() =>
            new Assignment(student, "Lab 1", "Details", Today.AddDays(1), Today, NowUtc));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_EmptyName_ThrowsArgumentException(string invalidName)
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);

        var exception = Assert.Throws<ArgumentException>(() =>
            new Assignment(instructor, invalidName, "Valid description", Today.AddDays(1), Today, NowUtc));

        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public void Constructor_NameExceedingMaxLength_ThrowsArgumentException()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var tooLong = new string('a', Assignment.MaximumNameLength + 1);

        var exception = Assert.Throws<ArgumentException>(() =>
            new Assignment(instructor, tooLong, "Valid description", Today.AddDays(1), Today, NowUtc));

        Assert.Equal("name", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_EmptyDescription_ThrowsArgumentException(string invalidDescription)
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);

        var exception = Assert.Throws<ArgumentException>(() =>
            new Assignment(instructor, "Lab 1", invalidDescription, Today.AddDays(1), Today, NowUtc));

        Assert.Equal("description", exception.ParamName);
    }

    [Fact]
    public void Constructor_DescriptionExceedingMaxLength_ThrowsArgumentException()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var tooLong = new string('b', Assignment.MaximumDescriptionLength + 1);

        var exception = Assert.Throws<ArgumentException>(() =>
            new Assignment(instructor, "Lab 1", tooLong, Today.AddDays(1), Today, NowUtc));

        Assert.Equal("description", exception.ParamName);
    }

    [Fact]
    public void Constructor_PastDueDate_ThrowsArgumentException()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);

        var exception = Assert.Throws<ArgumentException>(() =>
            new Assignment(instructor, "Lab 1", "Details", Today.AddDays(-1), Today, NowUtc));

        Assert.Equal("dueDate", exception.ParamName);
    }

    [Fact]
    public void Constructor_DefaultDueDate_ThrowsArgumentException()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);

        var exception = Assert.Throws<ArgumentException>(() =>
            new Assignment(instructor, "Lab 1", "Details", default, Today, NowUtc));

        Assert.Equal("dueDate", exception.ParamName);
    }
}
