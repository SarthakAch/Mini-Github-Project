using AssignmentWorkflow.Domain;
using Xunit;

namespace AssignmentWorkflow.Tests;

public sealed class SubmissionTests
{
    private static readonly DateOnly DueDate = new(2026, 12, 10);
    private static readonly DateOnly Today = new(2026, 12, 6);
    private static readonly DateTimeOffset OnTimeUtc = new(2026, 12, 10, 23, 59, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LateUtc = new(2026, 12, 11, 0, 1, 0, TimeSpan.Zero);

    [Fact]
    public void Constructor_ValidOnTimeSubmission_CreatesPendingOnTimeRecord()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var student = new User("Sarthak Acharya", UserRole.Student);
        var assignment = new Assignment(instructor, "Lab 1", "Details", DueDate, Today, OnTimeUtc);

        var submission = new Submission(
            student,
            assignment,
            "  https://localhost/repos/lab-1  ",
            OnTimeUtc);

        Assert.NotEqual(Guid.Empty, submission.SubmissionId);
        Assert.Equal(student.UserId, submission.StudentId);
        Assert.Equal(assignment.AssignmentId, submission.AssignmentId);
        Assert.Equal("https://localhost/repos/lab-1", submission.RepositoryUrl);
        Assert.Equal(OnTimeUtc, submission.SubmittedAtUtc);
        Assert.False(submission.IsLate);
        Assert.Equal(SubmissionTimeliness.OnTime, submission.Timeliness);
        Assert.Equal(SubmissionReviewStatus.Pending, submission.Status);
    }

    [Fact]
    public void Constructor_SubmittedAfterDueDate_MarksLate()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var student = new User("Sarthak", UserRole.Student);
        var assignment = new Assignment(instructor, "Lab 1", "Details", DueDate, Today, OnTimeUtc);

        var submission = new Submission(student, assignment, "https://localhost/repos/lab-1", LateUtc);

        Assert.True(submission.IsLate);
        Assert.Equal(SubmissionTimeliness.Late, submission.Timeliness);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-a-url")]
    [InlineData("ftp://localhost/repos/lab-1")]
    [InlineData("mailto:student@localhost")]
    public void Constructor_InvalidRepositoryUrl_ThrowsArgumentException(string invalidUrl)
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var student = new User("Sarthak", UserRole.Student);
        var assignment = new Assignment(instructor, "Lab 1", "Details", DueDate, Today, OnTimeUtc);

        var exception = Assert.Throws<ArgumentException>(() =>
            new Submission(student, assignment, invalidUrl, OnTimeUtc));

        Assert.Equal("repositoryUrl", exception.ParamName);
    }

    [Fact]
    public void Constructor_InstructorAttemptingToSubmit_ThrowsUnauthorizedAccessException()
    {
        var instructor = new User("Dr. Ada", UserRole.Instructor);
        var assignment = new Assignment(instructor, "Lab 1", "Details", DueDate, Today, OnTimeUtc);

        Assert.Throws<UnauthorizedAccessException>(() =>
            new Submission(instructor, assignment, "https://localhost/repos/lab-1", OnTimeUtc));
    }
}
