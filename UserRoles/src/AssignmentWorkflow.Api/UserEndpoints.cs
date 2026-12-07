using AssignmentWorkflow.Application;
using AssignmentWorkflow.Contracts;

namespace AssignmentWorkflow.Api;

/// <summary>Translates user requests and responses without implementing domain rules.</summary>
public sealed class UserEndpoints
{
    private readonly UserRegistrationService service;
    private readonly ILogger<UserEndpoints> logger;

    /// <summary>Creates the endpoint handler using constructor injection.</summary>
    public UserEndpoints(UserRegistrationService service, ILogger<UserEndpoints> logger)
    {
        this.service = service;
        this.logger = logger;
    }

    /// <summary>Creates a user and returns confirmation only after persistence succeeds.</summary>
    public async Task<IResult> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var user = await service.RegisterAsync(request.Name, request.UserRole, cancellationToken);
            logger.LogInformation("User {UserId} created with role {UserRole}.", user.UserId, user.Role);
            return Results.Created($"/api/users/{user.UserId}", new UserResponse(user.UserId, user.Name, user.Role));
        }
        catch (ArgumentException exception) when (exception.ParamName is "name" or "role")
        {
            var field = exception.ParamName == "role" ? "userRole" : "name";
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [field] = [exception.Message]
            });
        }
    }

    /// <summary>Returns persisted user details for the creation Location URL.</summary>
    public async Task<IResult> FindAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await service.FindAsync(userId, cancellationToken);
        if (user is null)
        {
            return Results.NotFound();
        }
        return Results.Ok(new UserResponse(user.UserId, user.Name, user.Role));
    }

    /// <summary>Returns all registered users for role-switching and administration.</summary>
    public async Task<IResult> ListAsync(CancellationToken cancellationToken)
    {
        var users = await service.ListAllAsync(cancellationToken);
        var response = users
            .Select(user => new UserResponse(user.UserId, user.Name, user.Role))
            .ToArray();
        return Results.Ok(response);
    }
}
