using AssignmentWorkflow.Contracts;
using Microsoft.AspNetCore.Components;

namespace AssignmentWorkflow.Components;

/// <summary>Reusable Fluent UI form component for instructor assignment creation.</summary>
public sealed partial class AssignmentCreationForm : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource lifetimeCts = new();
    private string instructorIdText = string.Empty;
    private string name = string.Empty;
    private string description = string.Empty;
    private DateTime? selectedDueDate = DateTime.Today;
    private bool isSubmitting;
    private string? confirmationMessage;
    private string? errorMessage;

    /// <summary>Injected API client for submitting assignment creation requests.</summary>
    [Inject]
    public required IAssignmentApiClient ApiClient { get; set; }

    /// <summary>Optional callback invoked when an assignment is successfully created.</summary>
    [Parameter]
    public EventCallback<AssignmentResponse> OnAssignmentCreated { get; set; }

    private async Task HandleSubmitAsync()
    {
        confirmationMessage = null;
        errorMessage = null;

        if (!Guid.TryParse(instructorIdText, out var instructorId))
        {
            errorMessage = "Enter a valid Instructor ID (GUID).";
            return;
        }

        DateOnly? dueDate = selectedDueDate.HasValue
            ? DateOnly.FromDateTime(selectedDueDate.Value)
            : null;

        isSubmitting = true;
        try
        {
            var request = new CreateAssignmentRequest(instructorId, name, description, dueDate);
            var result = await ApiClient.CreateAssignmentAsync(request, lifetimeCts.Token);

            if (result.Succeeded && result.Assignment is not null)
            {
                confirmationMessage = result.Assignment.ConfirmationMessage;
                name = string.Empty;
                description = string.Empty;
                selectedDueDate = DateTime.Today;

                if (OnAssignmentCreated.HasDelegate)
                {
                    await OnAssignmentCreated.InvokeAsync(result.Assignment);
                }
            }
            else
            {
                errorMessage = result.ErrorMessage ?? "Unable to create the assignment.";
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
