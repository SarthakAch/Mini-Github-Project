using AssignmentWorkflow.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AssignmentWorkflow.Tests;

// A real, isolated relational database for each test; production still uses SQL Server.
internal sealed class RegistrationApiFactory : WebApplicationFactory<Program>
{
    internal const string TestKey = "test-only-registration-key";
    private readonly SqliteConnection connection;

    internal RegistrationApiFactory()
    {
        connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    internal AssignmentDbContext CreateContext()
    {
        return new AssignmentDbContext(new DbContextOptionsBuilder<AssignmentDbContext>()
            .UseSqlite(connection).Options);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RegistrationAdmin:Key"] = TestKey
            });
        });
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<AssignmentDbContext>();
            services.AddScoped<AssignmentDbContext>(_ => CreateContext());
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            connection.Dispose();
        }
    }
}
