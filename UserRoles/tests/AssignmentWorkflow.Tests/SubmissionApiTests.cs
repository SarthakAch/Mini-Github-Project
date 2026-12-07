using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AssignmentWorkflow.Contracts;
using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AssignmentWorkflow.Tests;

public sealed class SubmissionApiTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters =
        {
            new JsonStringEnumConverter<UserRole>(allowIntegerValues: false),
            new JsonStringEnumConverter<SubmissionReviewStatus>(allowIntegerValues: false)
        }
    };

    [Fact]
    public async Task PostSubmission_ValidRequestAndResubmission_PersistsBothAndLatestReturnsMostRecent()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var instructorId = await CreateUserAsync(client, "Dr. Ada", UserRole.Instructor);
        var studentId = await CreateUserAsync(client, "Sarthak Acharya", UserRole.Student);
        var assignmentId = await CreateAssignmentAsync(client, instructorId, "Submission Lab", 5);

        var firstResponse = await client.PostAsJsonAsync(
            "/api/submissions",
            new SubmitAssignmentRequest(studentId, assignmentId, "https://localhost/repos/sub-v1"),
            JsonOptions);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        var first = await firstResponse.Content.ReadFromJsonAsync<SubmissionResponse>(JsonOptions);
        Assert.NotNull(first);
        Assert.False(first.IsLate);
        Assert.Equal("On Time", first.TimelinessStatus);
        Assert.Equal(SubmissionReviewStatus.Pending, first.Status);
        Assert.Equal($"/api/submissions/{first.SubmissionId}", firstResponse.Headers.Location?.ToString());

        await Task.Delay(25);

        var secondResponse = await client.PostAsJsonAsync(
            "/api/submissions",
            new SubmitAssignmentRequest(studentId, assignmentId, "https://localhost/repos/sub-v2"),
            JsonOptions);
        Assert.Equal(HttpStatusCode.Created, secondResponse.StatusCode);
        var second = await secondResponse.Content.ReadFromJsonAsync<SubmissionResponse>(JsonOptions);
        Assert.NotNull(second);
        Assert.True(second.SubmittedAtUtc >= first.SubmittedAtUtc);

        var latestResponse = await client.GetAsync(
            $"/api/submissions/latest?studentId={studentId}&assignmentId={assignmentId}");
        Assert.Equal(HttpStatusCode.OK, latestResponse.StatusCode);
        var latest = await latestResponse.Content.ReadFromJsonAsync<SubmissionResponse>(JsonOptions);
        Assert.NotNull(latest);
        Assert.Equal(second.SubmissionId, latest.SubmissionId);
        Assert.Equal("https://localhost/repos/sub-v2", latest.RepositoryUrl);

        using var verifyContext = factory.CreateContext();
        Assert.Equal(2, await verifyContext.Submissions.CountAsync());
    }

    [Fact]
    public async Task PostSubmission_InvalidUrl_ReturnsBadRequestAndPersistsNothing()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var instructorId = await CreateUserAsync(client, "Dr. Ada", UserRole.Instructor);
        var studentId = await CreateUserAsync(client, "Sarthak", UserRole.Student);
        var assignmentId = await CreateAssignmentAsync(client, instructorId, "Submission Lab", 5);

        var response = await client.PostAsJsonAsync(
            "/api/submissions",
            new SubmitAssignmentRequest(studentId, assignmentId, "not-a-valid-url"),
            JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var verifyContext = factory.CreateContext();
        Assert.Equal(0, await verifyContext.Submissions.CountAsync());
    }

    [Fact]
    public async Task PostSubmission_InstructorRole_ReturnsForbidden()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var instructorId = await CreateUserAsync(client, "Dr. Ada", UserRole.Instructor);
        var assignmentId = await CreateAssignmentAsync(client, instructorId, "Submission Lab", 5);

        var response = await client.PostAsJsonAsync(
            "/api/submissions",
            new SubmitAssignmentRequest(instructorId, assignmentId, "https://localhost/repos/lab"),
            JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PostSubmission_UnknownStudentOrAssignment_ReturnsNotFound()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var instructorId = await CreateUserAsync(client, "Dr. Ada", UserRole.Instructor);
        var studentId = await CreateUserAsync(client, "Sarthak", UserRole.Student);
        var assignmentId = await CreateAssignmentAsync(client, instructorId, "Submission Lab", 5);

        var unknownStudent = await client.PostAsJsonAsync(
            "/api/submissions",
            new SubmitAssignmentRequest(Guid.NewGuid(), assignmentId, "https://localhost/repos/a"),
            JsonOptions);
        var unknownAssignment = await client.PostAsJsonAsync(
            "/api/submissions",
            new SubmitAssignmentRequest(studentId, Guid.NewGuid(), "https://localhost/repos/a"),
            JsonOptions);

        Assert.Equal(HttpStatusCode.NotFound, unknownStudent.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownAssignment.StatusCode);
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

    private static async Task<Guid> CreateAssignmentAsync(HttpClient client, Guid instructorId, string name, int daysAhead)
    {
        var dueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(daysAhead));
        var response = await client.PostAsJsonAsync(
            "/api/assignments",
            new CreateAssignmentRequest(instructorId, name, "Assignment details.", dueDate),
            JsonOptions);
        response.EnsureSuccessStatusCode();
        var assignment = await response.Content.ReadFromJsonAsync<AssignmentResponse>(JsonOptions);
        return assignment!.AssignmentId;
    }
}
