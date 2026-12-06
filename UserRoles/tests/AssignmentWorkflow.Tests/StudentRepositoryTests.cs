using AssignmentWorkflow.Domain;
using Xunit;

namespace AssignmentWorkflow.Tests;

public sealed class StudentRepositoryTests
{
    private static readonly DateOnly Today = new(2026, 12, 6);
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 6, 16, 30, 0, TimeSpan.Zero);

    [Fact]
    public void Constructor_ValidStudentAndAssignment_CreatesLinkedRepositoryRecord()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var student = new User("Sarthak Acharya", UserRole.Student);
        var assignment = new Assignment(instructor, "Clean Architecture Lab", "Build specs.", Today.AddDays(5), Today, NowUtc);

        var record = new StudentRepository(student, assignment, NowUtc);

        Assert.NotEqual(Guid.Empty, record.StudentRepositoryId);
        Assert.Equal(student.UserId, record.StudentId);
        Assert.Equal(assignment.AssignmentId, record.AssignmentId);
        Assert.Equal("clean-architecture-lab-sarthak-acharya", record.RepositoryName);
        Assert.Equal(NowUtc, record.AcceptedAtUtc);
    }

    [Fact]
    public void Constructor_InstructorUser_ThrowsUnauthorizedAccessException()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var assignment = new Assignment(instructor, "Lab 1", "Details", Today.AddDays(3), Today, NowUtc);

        Assert.Throws<UnauthorizedAccessException>(() => new StudentRepository(instructor, assignment, NowUtc));
    }

    [Fact]
    public void Constructor_NullStudentOrAssignment_ThrowsArgumentNullException()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var student = new User("Sarthak", UserRole.Student);
        var assignment = new Assignment(instructor, "Lab 1", "Details", Today.AddDays(3), Today, NowUtc);

        Assert.Throws<ArgumentNullException>(() => new StudentRepository(null!, assignment, NowUtc));
        Assert.Throws<ArgumentNullException>(() => new StudentRepository(student, null!, NowUtc));
    }
}
