using AssignmentWorkflow.Contracts;
using Microsoft.AspNetCore.Components;

namespace AssignmentWorkflow.Components;

/// <summary>Fluent UI component rendering the chronological history log for a specific submission.</summary>
public sealed partial class SubmissionHistoryLog : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource lifetimeCts = new();
    private IReadOnlyList<SubmissionHistoryEntryResponse> entries = [];
    private bool isLoading;
    private string? errorMessage;

    /// <summary>Injected API client for fetching submission history.</summary>
    [Inject]
    public required IAssignmentApiClient ApiClient { get; set; }

    /// <summary>The submission whose chronological history is displayed.</summary>
    [Parameter]
    public Guid SubmissionId { get; set; }

    /// <summary>Loads history whenever the SubmissionId parameter changes.</summary>
    protected override async Task OnParametersSetAsync()
    {
        if (SubmissionId == Guid.Empty)
        {
            entries = [];
            return;
        }

        isLoading = true;
        errorMessage = null;
        try
        {
            var result = await ApiClient.GetSubmissionHistoryAsync(SubmissionId, lifetimeCts.Token);
            if (result.Succeeded)
            {
                entries = result.Entries;
            }
            else
            {
                entries = [];
                errorMessage = result.ErrorMessage ?? "Unable to load submission history.";
            }
        }
        finally
        {
            isLoading = false;
        }
    }

    /// <summary>Cancels in-flight HTTP calls on disposal.</summary>
    public void Dispose()
    {
        lifetimeCts.Cancel();
        lifetimeCts.Dispose();
    }
}
