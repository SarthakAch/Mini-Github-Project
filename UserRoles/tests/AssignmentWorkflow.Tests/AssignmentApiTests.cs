using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AssignmentWorkflow.Contracts;
using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AssignmentWorkflow.Tests;

public sealed class AssignmentApiTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter<UserRole>(allowIntegerValues: false) }
    };

    [Fact]
    public async Task PostAssignment_ValidInstructorRequest_ReturnsCreatedWithConfirmationAndPersistsRow()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var instructorId = await CreateUserAsync(client, "Dr. Ada", UserRole.Instructor);
        var dueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7));

        var response = await client.PostAsJsonAsync(
            "/api/assignments",
            new CreateAssignmentRequest(instructorId, "Sprint 3 Lab", "Build assignment creation.", dueDate),
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<AssignmentResponse>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal(instructorId, created.InstructorId);
        Assert.Equal("Sprint 3 Lab", created.Name);
        Assert.Equal("Build assignment creation.", created.Description);
        Assert.Equal(dueDate, created.DueDate);
        Assert.Contains("created successfully", created.ConfirmationMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Equal($"/api/assignments/{created.AssignmentId}", response.Headers.Location?.ToString());

        using var verifyContext = factory.CreateContext();
        var stored = await verifyContext.Assignments.SingleOrDefaultAsync(a => a.AssignmentId == created.AssignmentId);
        Assert.NotNull(stored);
        Assert.Equal(created.Name, stored.Name);

        var getResponse = await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task PostAssignment_EmptyNameOrDescription_ReturnsBadRequestAndPersistsNothing()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var instructorId = await CreateUserAsync(client, "Dr. Ada", UserRole.Instructor);
        var dueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5));

        var blankNameResponse = await client.PostAsJsonAsync(
            "/api/assignments",
            new CreateAssignmentRequest(instructorId, "   ", "Valid description", dueDate),
            JsonOptions);
        var blankDescResponse = await client.PostAsJsonAsync(
            "/api/assignments",
            new CreateAssignmentRequest(instructorId, "Valid name", "", dueDate),
            JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, blankNameResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, blankDescResponse.StatusCode);

        using var verifyContext = factory.CreateContext();
        Assert.Equal(0, await verifyContext.Assignments.CountAsync());
    }

    [Fact]
    public async Task PostAssignment_PastDueDate_ReturnsBadRequestAndPersistsNothing()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var instructorId = await CreateUserAsync(client, "Dr. Ada", UserRole.Instructor);
        var pastDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1));

        var response = await client.PostAsJsonAsync(
            "/api/assignments",
            new CreateAssignmentRequest(instructorId, "Late Lab", "Details", pastDate),
            JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var verifyContext = factory.CreateContext();
        Assert.Equal(0, await verifyContext.Assignments.CountAsync());
    }

    [Fact]
    public async Task PostAssignment_StudentUser_ReturnsForbidden()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var studentId = await CreateUserAsync(client, "Sarthak", UserRole.Student);
        var dueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3));

        var response = await client.PostAsJsonAsync(
            "/api/assignments",
            new CreateAssignmentRequest(studentId, "Unauthorized Lab", "Details", dueDate),
            JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PostAssignment_UnknownInstructor_ReturnsNotFound()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var dueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3));

        var response = await client.PostAsJsonAsync(
            "/api/assignments",
            new CreateAssignmentRequest(Guid.NewGuid(), "Ghost Lab", "Details", dueDate),
            JsonOptions);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetAssignments_WhenNoneExist_ReturnsOkWithEmptyArray()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/assignments");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = await response.Content.ReadFromJsonAsync<List<AssignmentListItemResponse>>(JsonOptions);
        Assert.NotNull(items);
        Assert.Empty(items);
    }

    [Fact]
    public async Task GetAssignments_WhenAssignmentsExist_ReturnsAllOrderedByDueDate()
    {
        using var factory = new RegistrationApiFactory();
        using var client = factory.CreateClient();
        var instructorId = await CreateUserAsync(client, "Dr. Ada", UserRole.Instructor);
        var laterDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10));
        var earlierDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2));

        var firstPost = await client.PostAsJsonAsync(
            "/api/assignments",
            new CreateAssignmentRequest(instructorId, "Later Lab", "Due later.", laterDate),
            JsonOptions);
        var secondPost = await client.PostAsJsonAsync(
            "/api/assignments",
            new CreateAssignmentRequest(instructorId, "Earlier Lab", "Due sooner.", earlierDate),
            JsonOptions);
        firstPost.EnsureSuccessStatusCode();
        secondPost.EnsureSuccessStatusCode();

        var response = await client.GetAsync("/api/assignments");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = await response.Content.ReadFromJsonAsync<List<AssignmentListItemResponse>>(JsonOptions);
        Assert.NotNull(items);
        Assert.Equal(2, items.Count);
        Assert.Equal("Earlier Lab", items[0].Name);
        Assert.Equal("Due sooner.", items[0].Description);
        Assert.Equal(earlierDate, items[0].DueDate);
        Assert.Equal("Later Lab", items[1].Name);
        Assert.Equal("Due later.", items[1].Description);
        Assert.Equal(laterDate, items[1].DueDate);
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
}
