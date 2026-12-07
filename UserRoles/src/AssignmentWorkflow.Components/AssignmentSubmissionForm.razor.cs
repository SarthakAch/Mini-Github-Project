using AssignmentWorkflow.Contracts;
using Microsoft.AspNetCore.Components;

namespace AssignmentWorkflow.Components;

/// <summary>Reusable Fluent UI component for submitting a repository URL and displaying timeliness status.</summary>
public sealed partial class AssignmentSubmissionForm : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource lifetimeCts = new();
    private string studentIdText = string.Empty;
    private string assignmentIdText = string.Empty;
    private string repositoryUrl = string.Empty;
    private bool isSubmitting;
    private SubmissionResponse? latestSubmission;
    private string? errorMessage;

    /// <summary>Injected API client for submitting repository URLs.</summary>
    [Inject]
    public required IAssignmentApiClient ApiClient { get; set; }

    /// <summary>Optional pre-selected assignment identifier.</summary>
    [Parameter]
    public Guid? AssignmentId { get; set; }

    /// <summary>Optional callback invoked after a submission succeeds.</summary>
    [Parameter]
    public EventCallback<SubmissionResponse> OnSubmitted { get; set; }

    /// <summary>Syncs the optional AssignmentId parameter into the form field.</summary>
    protected override void OnParametersSet()
    {
        if (AssignmentId.HasValue && AssignmentId.Value != Guid.Empty)
        {
            assignmentIdText = AssignmentId.Value.ToString();
        }
    }

    private async Task HandleSubmitAsync()
    {
        errorMessage = null;

        if (!Guid.TryParse(studentIdText, out var studentId))
        {
            errorMessage = "Enter a valid Student ID (GUID).";
            return;
        }

        if (!Guid.TryParse(assignmentIdText, out var assignmentId))
        {
            errorMessage = "Enter a valid Assignment ID (GUID).";
            return;
        }

        isSubmitting = true;
        try
        {
            var request = new SubmitAssignmentRequest(studentId, assignmentId, repositoryUrl);
            var result = await ApiClient.SubmitAssignmentAsync(request, lifetimeCts.Token);

            if (result.Succeeded && result.Submission is not null)
            {
                latestSubmission = result.Submission;
                if (OnSubmitted.HasDelegate)
                {
                    await OnSubmitted.InvokeAsync(result.Submission);
                }
            }
            else
            {
                errorMessage = result.ErrorMessage ?? "Unable to submit the repository URL.";
            }
        }
        finally
        {
            isSubmitting = false;
        }
    }

    /// <summary>Cancels any in-flight HTTP request when the component is disposed.</summary>
    public void Dispose()
    {
        lifetimeCts.Cancel();
        lifetimeCts.Dispose();
    }
}
