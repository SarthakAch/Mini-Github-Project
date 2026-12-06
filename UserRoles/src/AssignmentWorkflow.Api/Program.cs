using System.Text.Json.Serialization;
using AssignmentWorkflow.Api;
using AssignmentWorkflow.Application;
using AssignmentWorkflow.Contracts;
using AssignmentWorkflow.Data;
using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;

const string BlazorCorsPolicy = "BlazorClient";

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<UserRole>(allowIntegerValues: false));
});
builder.Services.AddCors(options =>
{
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    options.AddPolicy(BlazorCorsPolicy, policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
        }
    });
});
builder.Services.AddOptions<AdminAccessOptions>()
    .Bind(builder.Configuration.GetSection(AdminAccessOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.Key), "Set RegistrationAdmin__Key before starting the API.")
    .ValidateOnStart();
builder.Services.AddDbContext<AssignmentDbContext>(options =>
{
    var connection = builder.Configuration[AssignmentDbContextFactory.ConnectionVariable]
        ?? throw new InvalidOperationException("Set ASSIGNMENT_DB_CONNECTION before using the API.");
    options.UseSqlServer(connection);
});
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<UserRegistrationService>();
builder.Services.AddScoped<UserEndpoints>();
builder.Services.AddScoped<IAssignmentRepository, AssignmentRepository>();
builder.Services.AddScoped<AssignmentCreationService>();
builder.Services.AddScoped<AssignmentQueryService>();
builder.Services.AddScoped<AssignmentEndpoints>();
builder.Services.AddSingleton<IAssignmentEventQueue, InMemoryAssignmentEventQueue>();
builder.Services.AddScoped<IStudentRepositoryStore, StudentRepositoryStore>();
builder.Services.AddScoped<AssignmentAcceptanceService>();
builder.Services.AddScoped<AssignmentAcceptanceEndpoints>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<AssignmentAcceptedEventProcessor>();
builder.Services.AddScoped<NotificationQueryService>();
builder.Services.AddScoped<NotificationEndpoints>();
builder.Services.AddHostedService<AssignmentAcceptedWorker>();

var app = builder.Build();
app.UseExceptionHandler();
app.UseCors(BlazorCorsPolicy);
var users = app.MapGroup("/api/users").AddEndpointFilter<AdminAccessFilter>();
users.MapPost("/", (CreateUserRequest request, UserEndpoints endpoints, CancellationToken cancellationToken) =>
    endpoints.CreateAsync(request, cancellationToken));
users.MapGet("/{userId:guid}", (Guid userId, UserEndpoints endpoints, CancellationToken cancellationToken) =>
    endpoints.FindAsync(userId, cancellationToken));

var assignments = app.MapGroup("/api/assignments");
assignments.MapGet("/", (AssignmentEndpoints endpoints, CancellationToken cancellationToken) =>
    endpoints.ListAsync(cancellationToken));
assignments.MapPost("/", (CreateAssignmentRequest request, AssignmentEndpoints endpoints, CancellationToken cancellationToken) =>
    endpoints.CreateAsync(request, cancellationToken));
assignments.MapGet("/{assignmentId:guid}", (Guid assignmentId, AssignmentEndpoints endpoints, CancellationToken cancellationToken) =>
    endpoints.FindAsync(assignmentId, cancellationToken));

var acceptances = app.MapGroup("/api/acceptances");
acceptances.MapPost("/", (AcceptAssignmentRequest request, AssignmentAcceptanceEndpoints endpoints, CancellationToken cancellationToken) =>
    endpoints.AcceptAsync(request, cancellationToken));
acceptances.MapGet("/{studentRepositoryId:guid}", (Guid studentRepositoryId, AssignmentAcceptanceEndpoints endpoints, CancellationToken cancellationToken) =>
    endpoints.FindAsync(studentRepositoryId, cancellationToken));

var notifications = app.MapGroup("/api/notifications");
notifications.MapGet("/{userId:guid}", (Guid userId, NotificationEndpoints endpoints, CancellationToken cancellationToken) =>
    endpoints.ListByUserAsync(userId, cancellationToken));
app.Run();

/// <summary>Exposes the API entry point to the integration test host.</summary>
public partial class Program { }
