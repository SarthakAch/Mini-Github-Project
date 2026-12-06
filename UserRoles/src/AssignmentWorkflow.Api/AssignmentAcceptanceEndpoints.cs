using AssignmentWorkflow.Application;
using AssignmentWorkflow.Contracts;
using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Api;

/// <summary>Translates assignment acceptance HTTP requests and responses without implementing domain rules.</summary>
public sealed class AssignmentAcceptanceEndpoints
{
    private const string RoutePrefix = "/api/acceptances";
    private readonly AssignmentAcceptanceService service;
    private readonly ILogger<AssignmentAcceptanceEndpoints> logger;

    /// <summary>Creates the endpoint handler using constructor injection.</summary>
    public AssignmentAcceptanceEndpoints(
        AssignmentAcceptanceService service,
        ILogger<AssignmentAcceptanceEndpoints> logger)
    {
        this.service = service;
        this.logger = logger;
    }

    /// <summary>Accepts an assignment for a student and returns a confirmation response after persistence succeeds.</summary>
    public async Task<IResult> AcceptAsync(AcceptAssignmentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var record = await service.AcceptAsync(request.StudentId, request.AssignmentId, cancellationToken);

            logger.LogInformation(
                "Student {StudentId} accepted assignment {AssignmentId}; created repository {StudentRepositoryId} ({RepositoryName}).",
                record.StudentId,
                record.AssignmentId,
                record.StudentRepositoryId,
                record.RepositoryName);

            return Results.Created($"{RoutePrefix}/{record.StudentRepositoryId}", ToResponse(record));
        }
        catch (ArgumentException exception)
        {
            var field = exception.ParamName switch
            {
                "studentId" => "studentId",
                "assignmentId" => "assignmentId",
                _ => "request"
            };

            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [field] = [exception.Message]
            });
        }
        catch (KeyNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Resource not found",
                detail: exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Student role required",
                detail: exception.Message);
        }
        catch (DuplicateAssignmentAcceptanceException exception)
        {
            logger.LogWarning(
                "Duplicate acceptance rejected for student {StudentId} and assignment {AssignmentId}.",
                exception.StudentId,
                exception.AssignmentId);

            return Results.Conflict(new AcceptanceErrorResponse(
                AcceptanceErrorResponse.AlreadyAcceptedErrorCode,
                exception.Message,
                exception.StudentId,
                exception.AssignmentId));
        }
    }

    /// <summary>Returns persisted acceptance details for the creation Location URL.</summary>
    public async Task<IResult> FindAsync(Guid studentRepositoryId, CancellationToken cancellationToken)
    {
        var record = await service.FindAsync(studentRepositoryId, cancellationToken);
        if (record is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(ToResponse(record));
    }

    private static AssignmentAcceptanceResponse ToResponse(StudentRepository record)
    {
        return new AssignmentAcceptanceResponse(
            record.StudentRepositoryId,
            record.StudentId,
            record.AssignmentId,
            record.RepositoryName,
            record.AcceptedAtUtc,
            $"Assignment accepted. Repository '{record.RepositoryName}' has been created.");
    }
}
