using AssignmentWorkflow.Application;
using AssignmentWorkflow.Contracts;
using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Api;

/// <summary>Translates instructor review and submission history HTTP requests without domain logic.</summary>
public sealed class InstructorReviewEndpoints
{
    private readonly InstructorReviewService service;
    private readonly ILogger<InstructorReviewEndpoints> logger;

    /// <summary>Creates the endpoint handler using constructor injection.</summary>
    public InstructorReviewEndpoints(
        InstructorReviewService service,
        ILogger<InstructorReviewEndpoints> logger)
    {
        this.service = service;
        this.logger = logger;
    }

    /// <summary>Lists all submissions for a specific assignment including student names and statuses.</summary>
    public async Task<IResult> ListAssignmentSubmissionsAsync(
        Guid assignmentId,
        CancellationToken cancellationToken)
    {
        try
        {
            var items = await service.ListAssignmentSubmissionsAsync(assignmentId, cancellationToken);
            logger.LogInformation(
                "Retrieved {Count} submissions for assignment {AssignmentId}.",
                items.Count,
                assignmentId);

            var response = items
                .Select(item => new AssignmentSubmissionListItemResponse(
                    item.Submission.SubmissionId,
                    item.Submission.StudentId,
                    item.StudentName,
                    item.Submission.AssignmentId,
                    item.Submission.RepositoryUrl,
                    item.Submission.SubmittedAtUtc,
                    item.AssignmentDueDate,
                    item.Submission.IsLate,
                    item.Submission.Timeliness == SubmissionTimeliness.Late ? "Late" : "On Time",
                    item.Submission.Status))
                .ToArray();

            return Results.Ok(response);
        }
        catch (KeyNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Assignment not found",
                detail: exception.Message);
        }
    }

    /// <summary>Marks a submission as Reviewed on behalf of a verified instructor.</summary>
    public async Task<IResult> MarkReviewedAsync(
        Guid submissionId,
        ReviewSubmissionRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await service.MarkReviewedAsync(
                submissionId,
                request.InstructorId,
                request.Status,
                cancellationToken);

            logger.LogInformation(
                "Submission {SubmissionId} marked as {Status} by instructor {InstructorId}.",
                updated.Submission.SubmissionId,
                updated.Submission.Status,
                request.InstructorId);

            var submission = updated.Submission;
            return Results.Ok(new SubmissionResponse(
                submission.SubmissionId,
                submission.StudentId,
                submission.AssignmentId,
                submission.RepositoryUrl,
                submission.SubmittedAtUtc,
                updated.AssignmentDueDate,
                submission.IsLate,
                submission.Timeliness == SubmissionTimeliness.Late ? "Late" : "On Time",
                submission.Status));
        }
        catch (ArgumentException exception)
        {
            var field = exception.ParamName switch
            {
                "submissionId" => "submissionId",
                "instructorId" => "instructorId",
                "desiredStatus" => "status",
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
                title: "Instructor role required",
                detail: exception.Message);
        }
    }

    /// <summary>Returns the chronological history log for a specific submission.</summary>
    public async Task<IResult> GetSubmissionHistoryAsync(
        Guid submissionId,
        CancellationToken cancellationToken)
    {
        try
        {
            var entries = await service.GetSubmissionHistoryAsync(submissionId, cancellationToken);
            return Results.Ok(ToHistoryResponses(entries));
        }
        catch (KeyNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Submission not found",
                detail: exception.Message);
        }
    }

    /// <summary>Returns the chronological submission history log across an assignment.</summary>
    public async Task<IResult> GetAssignmentHistoryAsync(
        Guid assignmentId,
        CancellationToken cancellationToken)
    {
        try
        {
            var entries = await service.GetAssignmentHistoryAsync(assignmentId, cancellationToken);
            return Results.Ok(ToHistoryResponses(entries));
        }
        catch (KeyNotFoundException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Assignment not found",
                detail: exception.Message);
        }
    }

    private static SubmissionHistoryEntryResponse[] ToHistoryResponses(IReadOnlyList<SubmissionHistoryEntry> entries)
    {
        return entries
            .Select(entry => new SubmissionHistoryEntryResponse(
                entry.SubmissionHistoryEntryId,
                entry.SubmissionId,
                entry.AssignmentId,
                entry.Action,
                entry.OccurredAtUtc))
            .ToArray();
    }
}
