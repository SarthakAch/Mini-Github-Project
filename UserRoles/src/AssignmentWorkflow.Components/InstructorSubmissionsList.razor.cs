using AssignmentWorkflow.Contracts;
using AssignmentWorkflow.Domain;
using Microsoft.AspNetCore.Components;

namespace AssignmentWorkflow.Components;

/// <summary>Fluent UI component allowing instructors to view submissions, mark them reviewed, and inspect history.</summary>
public sealed partial class InstructorSubmissionsList : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource lifetimeCts = new();
    private IReadOnlyList<AssignmentSubmissionListItemResponse> submissions = [];
    private bool isLoading;
    private Guid? busySubmissionId;
    private Guid? selectedHistorySubmissionId;
    private string? statusMessage;
    private string? errorMessage;

    /// <summary>Injected API client for instructor review operations.</summary>
    [Inject]
    public required IAssignmentApiClient ApiClient { get; set; }

    /// <summary>The assignment whose submissions are displayed.</summary>
    [Parameter]
    public Guid AssignmentId { get; set; }

    /// <summary>The reviewing instructor's identifier.</summary>
    [Parameter]
    public Guid InstructorId { get; set; }

    /// <summary>Loads assignment submissions whenever parameters change.</summary>
    protected override async Task OnParametersSetAsync()
    {
        if (AssignmentId != Guid.Empty)
        {
            await LoadSubmissionsAsync();
        }
    }

    /// <summary>Fetches all submissions for the selected assignment.</summary>
    public async Task LoadSubmissionsAsync()
    {
        isLoading = true;
        errorMessage = null;

        try
        {
            var result = await ApiClient.GetAssignmentSubmissionsAsync(AssignmentId, lifetimeCts.Token);
            if (result.Succeeded)
            {
                submissions = result.Submissions;
            }
            else
            {
                submissions = [];
                errorMessage = result.ErrorMessage ?? "Unable to load submissions.";
            }
        }
        finally
        {
            isLoading = false;
        }
    }

    private async Task MarkReviewedAsync(Guid submissionId)
    {
        statusMessage = null;
        errorMessage = null;

        if (InstructorId == Guid.Empty)
        {
            errorMessage = "Provide a valid Instructor ID to mark a submission as reviewed.";
            return;
        }

        busySubmissionId = submissionId;
        try
        {
            var request = new ReviewSubmissionRequest(InstructorId, SubmissionReviewStatus.Reviewed);
            var result = await ApiClient.MarkSubmissionReviewedAsync(submissionId, request, lifetimeCts.Token);

            if (result.Succeeded)
            {
                statusMessage = "Submission marked as Reviewed.";
                await LoadSubmissionsAsync();
            }
            else
            {
                errorMessage = result.ErrorMessage ?? "Unable to update submission status.";
            }
        }
        finally
        {
            busySubmissionId = null;
        }
    }

    private Task SelectHistoryAsync(Guid submissionId)
    {
        selectedHistorySubmissionId = submissionId;
        return Task.CompletedTask;
    }

    /// <summary>Cancels in-flight HTTP calls on disposal.</summary>
    public void Dispose()
    {
        lifetimeCts.Cancel();
        lifetimeCts.Dispose();
    }
}
