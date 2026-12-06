using AssignmentWorkflow.Application;
using AssignmentWorkflow.Contracts;
using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Api;

/// <summary>Translates assignment HTTP requests and responses without implementing domain rules.</summary>
public sealed class AssignmentEndpoints
{
    private const string RoutePrefix = "/api/assignments";
    private readonly AssignmentCreationService creationService;
    private readonly AssignmentQueryService queryService;
    private readonly ILogger<AssignmentEndpoints> logger;

    /// <summary>Creates the endpoint handler using constructor injection.</summary>
    public AssignmentEndpoints(
        AssignmentCreationService creationService,
        AssignmentQueryService queryService,
        ILogger<AssignmentEndpoints> logger)
    {
        this.creationService = creationService;
        this.queryService = queryService;
        this.logger = logger;
    }

    /// <summary>Creates an assignment and returns a confirmation response after persistence succeeds.</summary>
    public async Task<IResult> CreateAsync(CreateAssignmentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var assignment = await creationService.CreateAsync(
                request.InstructorId,
                request.Name,
                request.Description,
                request.DueDate,
                cancellationToken);

            logger.LogInformation(
                "Assignment {AssignmentId} created by instructor {InstructorId} with due date {DueDate}.",
                assignment.AssignmentId,
                assignment.InstructorId,
                assignment.DueDate);

            return Results.Created($"{RoutePrefix}/{assignment.AssignmentId}", ToResponse(assignment));
        }
        catch (ArgumentException exception)
        {
            var field = exception.ParamName switch
            {
                "instructorId" => "instructorId",
                "name" => "name",
                "description" => "description",
                "dueDate" => "dueDate",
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
                title: "Instructor not found",
                detail: exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Instructor role required",
                detail: exception.Message);
        }
    }

    /// <summary>Returns all available assignments ordered by due date.</summary>
    public async Task<IResult> ListAsync(CancellationToken cancellationToken)
    {
        var assignments = await queryService.GetAvailableAsync(cancellationToken);
        logger.LogInformation("Retrieved {Count} available assignments.", assignments.Count);

        var items = assignments
            .Select(assignment => new AssignmentListItemResponse(
                assignment.AssignmentId,
                assignment.InstructorId,
                assignment.Name,
                assignment.Description,
                assignment.DueDate,
                assignment.CreatedAtUtc))
            .ToArray();

        return Results.Ok(items);
    }

    /// <summary>Returns persisted assignment details for the creation Location URL.</summary>
    public async Task<IResult> FindAsync(Guid assignmentId, CancellationToken cancellationToken)
    {
        var assignment = await creationService.FindAsync(assignmentId, cancellationToken);
        if (assignment is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(ToResponse(assignment));
    }

    private static AssignmentResponse ToResponse(Assignment assignment)
    {
        return new AssignmentResponse(
            assignment.AssignmentId,
            assignment.InstructorId,
            assignment.Name,
            assignment.Description,
            assignment.DueDate,
            assignment.CreatedAtUtc,
            $"Assignment '{assignment.Name}' created successfully.");
    }
}
