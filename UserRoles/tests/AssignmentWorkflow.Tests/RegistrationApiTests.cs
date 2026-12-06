using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AssignmentWorkflow.Api;
using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AssignmentWorkflow.Tests;

public sealed class RegistrationApiTests
{
    private static HttpClient CreateClient(RegistrationApiFactory factory, string? key = RegistrationApiFactory.TestKey)
    {
        var client = factory.CreateClient();
        if (key is not null)
        {
            client.DefaultRequestHeaders.Add(AdminAccessOptions.HeaderName, key);
        }
        return client;
    }

    [Theory]
    [InlineData("Instructor", UserRole.Instructor)]
    [InlineData("Student", UserRole.Student)]
    public async Task RegistrationPersistsRoleAndReturnsRetrievableConfirmation(string role, UserRole expected)
    {
        using var factory = new RegistrationApiFactory();
        using var client = CreateClient(factory);
        using var response = await client.PostAsJsonAsync("/api/users", new { name = "  Test User  ", userRole = role });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("userId").GetGuid();
        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal("Test User", body.GetProperty("name").GetString());
        Assert.Equal(role, body.GetProperty("userRole").GetString());
        Assert.Equal($"/api/users/{id}", response.Headers.Location!.ToString());
        await using var context = factory.CreateContext();
        var saved = await context.Users.AsNoTracking().SingleAsync();
        Assert.Equal(id, saved.UserId);
        Assert.Equal(expected, saved.Role);
        using var read = await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        var retrieved = await read.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(role, retrieved.GetProperty("userRole").GetString());
    }

    [Theory]
    [InlineData("{\"name\":\"Test\",\"userRole\":\"Admin\"}")]
    [InlineData("{\"name\":\"Test\",\"userRole\":1}")]
    [InlineData("{\"name\":\"Test\",\"userRole\":\"1\"}")]
    [InlineData("{\"name\":\"Test\",\"userRole\":null}")]
    [InlineData("{\"name\":\"Test\"}")]
    [InlineData("{\"name\":\"   \",\"userRole\":\"Student\"}")]
    [InlineData("{\"userRole\":\"Student\"}")]
    [InlineData("{\"name\":null,\"userRole\":\"Student\"}")]
    [InlineData("{invalid-json")]
    public async Task InvalidRequestsReturnBadRequestWithoutPersisting(string json)
    {
        using var factory = new RegistrationApiFactory();
        using var client = CreateClient(factory);
        using var request = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.PostAsync("/api/users", request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await using var context = factory.CreateContext();
        Assert.Equal(0, await context.Users.CountAsync());
    }

    [Fact]
    public async Task LongNameIsRejectedWithoutPersisting()
    {
        using var factory = new RegistrationApiFactory();
        using var client = CreateClient(factory);
        using var response = await client.PostAsJsonAsync("/api/users", new { name = new string('x', User.MaximumNameLength + 1), userRole = "Student" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await using var context = factory.CreateContext();
        Assert.Equal(0, await context.Users.CountAsync());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("incorrect-key")]
    public async Task UserManagementRequiresAdministratorCredential(string? key)
    {
        using var factory = new RegistrationApiFactory();
        using var client = CreateClient(factory, key);
        using var post = await client.PostAsJsonAsync("/api/users", new { name = "Test", userRole = "Instructor" });
        using var get = await client.GetAsync($"/api/users/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, post.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, get.StatusCode);
        await using var context = factory.CreateContext();
        Assert.Equal(0, await context.Users.CountAsync());
    }

    [Fact]
    public async Task UnknownUserReturnsNotFound()
    {
        using var factory = new RegistrationApiFactory();
        using var client = CreateClient(factory);
        using var response = await client.GetAsync($"/api/users/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
