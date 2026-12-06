using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Contracts;

/// <summary>Input for administrator-managed user registration.</summary>
/// <param name="Name">The user's display name.</param>
/// <param name="UserRole">The assigned Instructor or Student role.</param>
public sealed record CreateUserRequest(string? Name, UserRole? UserRole);

/// <summary>Confirmation of a persisted user.</summary>
/// <param name="UserId">The generated identifier.</param>
/// <param name="Name">The stored display name.</param>
/// <param name="UserRole">The stored role.</param>
public sealed record UserResponse(Guid UserId, string Name, UserRole UserRole);
