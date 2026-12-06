using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AssignmentWorkflow.Contracts;
using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AssignmentWorkflow.Tests;

public sealed class AssignmentAcceptanceApiTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter<UserRole>(allowIntegerValues: false) }
    };

    [Fact]
    public async Task PostAcceptance_ValidStudentAndAssignment_ReturnsCreatedWithConfirmationAndPersistsRow()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var instructorId = await CreateUserAsync(client, "Dr. Ada", UserRole.Instructor);
        var studentId = await CreateUserAsync(client, "Sarthak Acharya", UserRole.Student);
        var assignmentId = await CreateAssignmentAsync(client, instructorId, "Sprint 5 Lab");

        var response = await client.PostAsJsonAsync(
            "/api/acceptances",
            new AcceptAssignmentRequest(studentId, assignmentId),
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<AssignmentAcceptanceResponse>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal(studentId, created.StudentId);
        Assert.Equal(assignmentId, created.AssignmentId);
        Assert.Equal("sprint-5-lab-sarthak-acharya", created.RepositoryName);
        Assert.Contains("accepted", created.ConfirmationMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Equal($"/api/acceptances/{created.StudentRepositoryId}", response.Headers.Location?.ToString());

        using var verifyContext = factory.CreateContext();
        var stored = await verifyContext.StudentRepositories
            .SingleOrDefaultAsync(r => r.StudentRepositoryId == created.StudentRepositoryId);
        Assert.NotNull(stored);
        Assert.Equal(studentId, stored.StudentId);
        Assert.Equal(assignmentId, stored.AssignmentId);

        var getResponse = await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task PostAcceptance_InstructorAttemptingToAccept_ReturnsForbidden()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var instructorId = await CreateUserAsync(client, "Dr. Ada", UserRole.Instructor);
        var assignmentId = await CreateAssignmentAsync(client, instructorId, "Sprint 5 Lab");

        var response = await client.PostAsJsonAsync(
            "/api/acceptances",
            new AcceptAssignmentRequest(instructorId, assignmentId),
            JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        using var verifyContext = factory.CreateContext();
        Assert.Equal(0, await verifyContext.StudentRepositories.CountAsync());
    }

    [Fact]
    public async Task PostAcceptance_UnknownStudentOrAssignment_ReturnsNotFound()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var instructorId = await CreateUserAsync(client, "Dr. Ada", UserRole.Instructor);
        var studentId = await CreateUserAsync(client, "Sarthak", UserRole.Student);
        var assignmentId = await CreateAssignmentAsync(client, instructorId, "Sprint 5 Lab");

        var unknownStudent = await client.PostAsJsonAsync(
            "/api/acceptances",
            new AcceptAssignmentRequest(Guid.NewGuid(), assignmentId),
            JsonOptions);
        var unknownAssignment = await client.PostAsJsonAsync(
            "/api/acceptances",
            new AcceptAssignmentRequest(studentId, Guid.NewGuid()),
            JsonOptions);

        Assert.Equal(HttpStatusCode.NotFound, unknownStudent.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownAssignment.StatusCode);
    }

    [Fact]
    public async Task PostAcceptance_EmptyIdentifiers_ReturnsBadRequest()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/acceptances",
            new AcceptAssignmentRequest(Guid.Empty, Guid.Empty),
            JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostAcceptance_DuplicateAcceptance_ReturnsConflictWithErrorCodeAndSingleRow()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var instructorId = await CreateUserAsync(client, "Dr. Ada", UserRole.Instructor);
        var studentId = await CreateUserAsync(client, "Sarthak Acharya", UserRole.Student);
        var assignmentId = await CreateAssignmentAsync(client, instructorId, "Sprint 6 Lab");

        var firstResponse = await client.PostAsJsonAsync(
            "/api/acceptances",
            new AcceptAssignmentRequest(studentId, assignmentId),
            JsonOptions);
        var duplicateResponse = await client.PostAsJsonAsync(
            "/api/acceptances",
            new AcceptAssignmentRequest(studentId, assignmentId),
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);

        var error = await duplicateResponse.Content.ReadFromJsonAsync<AcceptanceErrorResponse>(JsonOptions);
        Assert.NotNull(error);
        Assert.Equal(AcceptanceErrorResponse.AlreadyAcceptedErrorCode, error.ErrorCode);
        Assert.Contains("already been accepted", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(studentId, error.StudentId);
        Assert.Equal(assignmentId, error.AssignmentId);

        using var verifyContext = factory.CreateContext();
        Assert.Equal(1, await verifyContext.StudentRepositories.CountAsync());
    }

    [Fact]
    public async Task PostAcceptance_DifferentStudentSameAssignment_Succeeds()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var instructorId = await CreateUserAsync(client, "Dr. Ada", UserRole.Instructor);
        var firstStudentId = await CreateUserAsync(client, "Sarthak", UserRole.Student);
        var secondStudentId = await CreateUserAsync(client, "Jordan", UserRole.Student);
        var assignmentId = await CreateAssignmentAsync(client, instructorId, "Sprint 6 Lab");

        var firstResponse = await client.PostAsJsonAsync(
            "/api/acceptances",
            new AcceptAssignmentRequest(firstStudentId, assignmentId),
            JsonOptions);
        var secondResponse = await client.PostAsJsonAsync(
            "/api/acceptances",
            new AcceptAssignmentRequest(secondStudentId, assignmentId),
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, secondResponse.StatusCode);

        using var verifyContext = factory.CreateContext();
        Assert.Equal(2, await verifyContext.StudentRepositories.CountAsync());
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
}
