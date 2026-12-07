using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AssignmentWorkflow.Contracts;
using AssignmentWorkflow.Domain;
using Xunit;

namespace AssignmentWorkflow.Tests;

public sealed class InstructorReviewTests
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
    public async Task InstructorReviewWorkflow_ListsSubmissions_MarksReviewed_AndReturnsChronologicalHistory()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var instructorId = await CreateUserAsync(client, "Dr. Ada", UserRole.Instructor);
        var studentId = await CreateUserAsync(client, "Sarthak Acharya", UserRole.Student);
        var assignmentId = await CreateAssignmentAsync(client, instructorId, "Final Architecture Lab");

        var firstSub = await SubmitAsync(client, studentId, assignmentId, "https://localhost/repos/final-v1");
        await Task.Delay(25);
        var secondSub = await SubmitAsync(client, studentId, assignmentId, "https://localhost/repos/final-v2");

        // REV-01: View all submissions for the assignment with student name, timestamp, and status.
        var listResponse = await client.GetAsync($"/api/assignments/{assignmentId}/submissions");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await listResponse.Content.ReadFromJsonAsync<List<AssignmentSubmissionListItemResponse>>(JsonOptions);
        Assert.NotNull(list);
        Assert.Equal(2, list.Count);
        Assert.All(list, item =>
        {
            Assert.Equal("Sarthak Acharya", item.StudentName);
            Assert.Equal(SubmissionReviewStatus.Pending, item.Status);
        });

        // REV-02: Mark latest submission as Reviewed.
        using var patchRequest = new HttpRequestMessage(HttpMethod.Patch, $"/api/submissions/{secondSub.SubmissionId}/review")
        {
            Content = JsonContent.Create(
                new ReviewSubmissionRequest(instructorId, SubmissionReviewStatus.Reviewed),
                options: JsonOptions)
        };
        var reviewResponse = await client.SendAsync(patchRequest);
        Assert.Equal(HttpStatusCode.OK, reviewResponse.StatusCode);
        var reviewed = await reviewResponse.Content.ReadFromJsonAsync<SubmissionResponse>(JsonOptions);
        Assert.NotNull(reviewed);
        Assert.Equal(SubmissionReviewStatus.Reviewed, reviewed.Status);
        Assert.Equal(secondSub.SubmittedAtUtc, reviewed.SubmittedAtUtc);

        // REV-03 (Story #22): Chronological history for the reviewed submission (Resubmitted -> Reviewed).
        var submissionHistoryResponse = await client.GetAsync($"/api/submissions/{secondSub.SubmissionId}/history");
        Assert.Equal(HttpStatusCode.OK, submissionHistoryResponse.StatusCode);
        var subHistory = await submissionHistoryResponse.Content.ReadFromJsonAsync<List<SubmissionHistoryEntryResponse>>(JsonOptions);
        Assert.NotNull(subHistory);
        Assert.Equal(2, subHistory.Count);
        Assert.Equal(SubmissionHistoryEntry.ResubmittedAction, subHistory[0].Action);
        Assert.Equal(SubmissionHistoryEntry.ReviewedAction, subHistory[1].Action);
        Assert.True(subHistory[1].OccurredAtUtc >= subHistory[0].OccurredAtUtc);

        // REV-03 (Assignment-wide): Chronological history across the assignment (Submitted -> Resubmitted -> Reviewed).
        var assignmentHistoryResponse = await client.GetAsync($"/api/assignments/{assignmentId}/history");
        Assert.Equal(HttpStatusCode.OK, assignmentHistoryResponse.StatusCode);
        var asgHistory = await assignmentHistoryResponse.Content.ReadFromJsonAsync<List<SubmissionHistoryEntryResponse>>(JsonOptions);
        Assert.NotNull(asgHistory);
        Assert.Equal(3, asgHistory.Count);
        Assert.Equal(
            [
                SubmissionHistoryEntry.SubmittedAction,
                SubmissionHistoryEntry.ResubmittedAction,
                SubmissionHistoryEntry.ReviewedAction
            ],
            asgHistory.Select(entry => entry.Action).ToArray());
        Assert.Equal(firstSub.SubmissionId, asgHistory[0].SubmissionId);
    }

    [Fact]
    public async Task MarkReviewed_StudentAttemptingToReview_ReturnsForbidden()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var instructorId = await CreateUserAsync(client, "Dr. Ada", UserRole.Instructor);
        var studentId = await CreateUserAsync(client, "Sarthak", UserRole.Student);
        var assignmentId = await CreateAssignmentAsync(client, instructorId, "Review Auth Lab");
        var submission = await SubmitAsync(client, studentId, assignmentId, "https://localhost/repos/auth-lab");

        using var patchRequest = new HttpRequestMessage(HttpMethod.Patch, $"/api/submissions/{submission.SubmissionId}/review")
        {
            Content = JsonContent.Create(
                new ReviewSubmissionRequest(studentId, SubmissionReviewStatus.Reviewed),
                options: JsonOptions)
        };
        var response = await client.SendAsync(patchRequest);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ListSubmissionsAndHistory_UnknownIds_ReturnNotFound()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();

        var missingAssignment = await client.GetAsync($"/api/assignments/{Guid.NewGuid()}/submissions");
        var missingSubHistory = await client.GetAsync($"/api/submissions/{Guid.NewGuid()}/history");
        var missingAsgHistory = await client.GetAsync($"/api/assignments/{Guid.NewGuid()}/history");

        Assert.Equal(HttpStatusCode.NotFound, missingAssignment.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingSubHistory.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingAsgHistory.StatusCode);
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

    private static async Task<Guid> CreateAssignmentAsync(HttpClient client, Guid instructorId, string name)
    {
        var dueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5));
        var response = await client.PostAsJsonAsync(
            "/api/assignments",
            new CreateAssignmentRequest(instructorId, name, "Assignment details.", dueDate),
            JsonOptions);
        response.EnsureSuccessStatusCode();
        var assignment = await response.Content.ReadFromJsonAsync<AssignmentResponse>(JsonOptions);
        return assignment!.AssignmentId;
    }

    private static async Task<SubmissionResponse> SubmitAsync(
        HttpClient client,
        Guid studentId,
        Guid assignmentId,
        string url)
    {
        var response = await client.PostAsJsonAsync(
            "/api/submissions",
            new SubmitAssignmentRequest(studentId, assignmentId, url),
            JsonOptions);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SubmissionResponse>(JsonOptions))!;
    }
}
