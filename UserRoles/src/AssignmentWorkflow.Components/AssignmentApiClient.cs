using System.Net.Http.Json;
using System.Text.Json;
using AssignmentWorkflow.Contracts;

namespace AssignmentWorkflow.Components;

/// <summary>Calls the Minimal API assignment endpoints without embedding domain rules in the UI.</summary>
public sealed class AssignmentApiClient : IAssignmentApiClient
{
    private const string AssignmentsEndpoint = "api/assignments";
    private const string AcceptancesEndpoint = "api/acceptances";
    private readonly HttpClient httpClient;

    /// <summary>Creates the client with an injected HttpClient.</summary>
    public AssignmentApiClient(HttpClient httpClient)
    {
        this.httpClient = httpClient;
    }

    /// <summary>Posts assignment details to the API and parses the confirmation or problem response.</summary>
    public async Task<AssignmentSubmissionResult> CreateAssignmentAsync(
        CreateAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(AssignmentsEndpoint, request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            var created = await response.Content.ReadFromJsonAsync<AssignmentResponse>(cancellationToken);
            return new AssignmentSubmissionResult(true, created, null);
        }

        var errorMessage = await ReadErrorMessageAsync(response, cancellationToken);
        return new AssignmentSubmissionResult(false, null, errorMessage);
    }

    /// <summary>Fetches all available assignments from the API.</summary>
    public async Task<AssignmentListResult> GetAssignmentsAsync(CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(AssignmentsEndpoint, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            var items = await response.Content.ReadFromJsonAsync<List<AssignmentListItemResponse>>(cancellationToken)
                ?? [];
            return new AssignmentListResult(true, items, null);
        }

        var errorMessage = await ReadErrorMessageAsync(response, cancellationToken);
        return new AssignmentListResult(false, [], errorMessage);
    }

    /// <summary>Posts a student assignment acceptance request and parses the confirmation or error response.</summary>
    public async Task<AssignmentAcceptanceResult> AcceptAssignmentAsync(
        AcceptAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(AcceptancesEndpoint, request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            var accepted = await response.Content.ReadFromJsonAsync<AssignmentAcceptanceResponse>(cancellationToken);
            return new AssignmentAcceptanceResult(true, accepted, null);
        }

        if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            var conflict = await response.Content.ReadFromJsonAsync<AcceptanceErrorResponse>(cancellationToken);
            if (conflict is not null)
            {
                return new AssignmentAcceptanceResult(false, null, conflict.Message, conflict.ErrorCode);
            }
        }

        var errorMessage = await ReadErrorMessageAsync(response, cancellationToken);
        return new AssignmentAcceptanceResult(false, null, errorMessage);
    }

    private static async Task<string> ReadErrorMessageAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return $"Request failed with status {(int)response.StatusCode}.";
        }

        try
        {
            using var document = JsonDocument.Parse(raw);
            if (document.RootElement.TryGetProperty("errors", out var errors))
            {
                foreach (var property in errors.EnumerateObject())
                {
                    foreach (var message in property.Value.EnumerateArray())
                    {
                        var text = message.GetString();
                        if (!string.IsNullOrWhiteSpace(text))
                        {
                            return text;
                        }
                    }
                }
            }

            if (document.RootElement.TryGetProperty("detail", out var detail))
            {
                var detailText = detail.GetString();
                if (!string.IsNullOrWhiteSpace(detailText))
                {
                    return detailText;
                }
            }
        }
        catch (JsonException)
        {
            return raw;
        }

        return $"Request failed with status {(int)response.StatusCode}.";
    }
}
