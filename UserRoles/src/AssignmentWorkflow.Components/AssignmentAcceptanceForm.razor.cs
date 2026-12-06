using AssignmentWorkflow.Contracts;
using Microsoft.AspNetCore.Components;

namespace AssignmentWorkflow.Components;

/// <summary>Reusable Fluent UI component allowing a student to accept an assignment.</summary>
public sealed partial class AssignmentAcceptanceForm : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource lifetimeCts = new();
    private string studentIdText = string.Empty;
    private string assignmentIdText = string.Empty;
    private bool isSubmitting;
    private string? confirmationMessage;
    private string? errorMessage;

    /// <summary>Injected API client for submitting assignment acceptance requests.</summary>
    [Inject]
    public required IAssignmentApiClient ApiClient { get; set; }

    /// <summary>Optional pre-selected assignment identifier.</summary>
    [Parameter]
    public Guid? AssignmentId { get; set; }

    /// <summary>Optional callback invoked after an assignment is accepted.</summary>
    [Parameter]
    public EventCallback<AssignmentAcceptanceResponse> OnAssignmentAccepted { get; set; }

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
        confirmationMessage = null;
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
            var request = new AcceptAssignmentRequest(studentId, assignmentId);
            var result = await ApiClient.AcceptAssignmentAsync(request, lifetimeCts.Token);

            if (result.Succeeded && result.Acceptance is not null)
            {
                confirmationMessage = result.Acceptance.ConfirmationMessage;

                if (OnAssignmentAccepted.HasDelegate)
                {
                    await OnAssignmentAccepted.InvokeAsync(result.Acceptance);
                }
            }
            else if (result.ErrorCode == AcceptanceErrorResponse.AlreadyAcceptedErrorCode)
            {
                errorMessage = "You have already accepted this assignment. Each assignment can only be accepted once.";
            }
            else
            {
                errorMessage = result.ErrorMessage ?? "Unable to accept the assignment.";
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
