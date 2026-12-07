using AssignmentWorkflow.Application;
using AssignmentWorkflow.Contracts;
using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Api;

/// <summary>Translates submission HTTP requests and responses without implementing domain rules.</summary>
public sealed class SubmissionEndpoints
{
    private const string RoutePrefix = "/api/submissions";
    private readonly SubmissionService service;
    private readonly ILogger<SubmissionEndpoints> logger;

    /// <summary>Creates the endpoint handler using constructor injection.</summary>
    public SubmissionEndpoints(SubmissionService service, ILogger<SubmissionEndpoints> logger)
    {
        this.service = service;
        this.logger = logger;
    }

    /// <summary>Records a student's repository URL submission and returns timeliness status.</summary>
    public async Task<IResult> SubmitAsync(SubmitAssignmentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await service.SubmitAsync(
                request.StudentId,
                request.AssignmentId,
                request.RepositoryUrl,
                cancellationToken);

            logger.LogInformation(
                "Submission {SubmissionId} recorded for student {StudentId} on assignment {AssignmentId} (IsLate={IsLate}).",
                result.Submission.SubmissionId,
                result.Submission.StudentId,
                result.Submission.AssignmentId,
                result.Submission.IsLate);

            return Results.Created($"{RoutePrefix}/{result.Submission.SubmissionId}", ToResponse(result));
        }
        catch (ArgumentException exception)
        {
            var field = exception.ParamName switch
            {
                "studentId" => "studentId",
                "assignmentId" => "assignmentId",
                "repositoryUrl" => "repositoryUrl",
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
    }

    /// <summary>Returns a persisted submission by identifier.</summary>
    public async Task<IResult> FindAsync(Guid submissionId, CancellationToken cancellationToken)
    {
        var result = await service.FindAsync(submissionId, cancellationToken);
        if (result is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(ToResponse(result));
    }

    /// <summary>Returns the latest submission and due-date timeliness status for a student and assignment.</summary>
    public async Task<IResult> GetLatestAsync(Guid studentId, Guid assignmentId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await service.GetLatestAsync(studentId, assignmentId, cancellationToken);
            if (result is null)
            {
                return Results.NotFound();
            }

            return Results.Ok(ToResponse(result));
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
    }

    private static SubmissionResponse ToResponse(SubmissionWithDueDate result)
    {
        var submission = result.Submission;
        var timelinessLabel = submission.Timeliness == SubmissionTimeliness.Late ? "Late" : "On Time";
        return new SubmissionResponse(
            submission.SubmissionId,
            submission.StudentId,
            submission.AssignmentId,
            submission.RepositoryUrl,
            submission.SubmittedAtUtc,
            result.AssignmentDueDate,
            submission.IsLate,
            timelinessLabel,
            submission.Status);
    }
}
