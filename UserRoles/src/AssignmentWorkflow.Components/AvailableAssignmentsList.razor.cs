using AssignmentWorkflow.Contracts;
using Microsoft.AspNetCore.Components;

namespace AssignmentWorkflow.Components;

/// <summary>Reusable Fluent UI component that fetches and displays available assignments for students.</summary>
public sealed partial class AvailableAssignmentsList : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource lifetimeCts = new();
    private IReadOnlyList<AssignmentListItemResponse> assignments = [];
    private bool isLoading = true;
    private string? errorMessage;

    /// <summary>Injected API client for retrieving available assignments.</summary>
    [Inject]
    public required IAssignmentApiClient ApiClient { get; set; }

    /// <summary>Fetches the assignment list when the component initializes.</summary>
    protected override async Task OnInitializedAsync()
    {
        await LoadAssignmentsAsync();
    }

    /// <summary>Reloads available assignments from the API.</summary>
    public async Task LoadAssignmentsAsync()
    {
        isLoading = true;
        errorMessage = null;

        try
        {
            var result = await ApiClient.GetAssignmentsAsync(lifetimeCts.Token);
            if (result.Succeeded)
            {
                assignments = result.Assignments;
            }
            else
            {
                assignments = [];
                errorMessage = result.ErrorMessage ?? "Unable to load available assignments.";
            }
        }
        finally
        {
            isLoading = false;
        }
    }

    /// <summary>Cancels any in-flight HTTP request when the component is disposed.</summary>
    public void Dispose()
    {
        lifetimeCts.Cancel();
        lifetimeCts.Dispose();
    }
}
