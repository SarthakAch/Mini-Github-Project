using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AssignmentWorkflow.Contracts;
using AssignmentWorkflow.Domain;

namespace AssignmentWorkflow.Components;

/// <summary>Calls the Minimal API endpoints without embedding domain rules in the UI.</summary>
public sealed class AssignmentApiClient : IAssignmentApiClient
{
    private const string AssignmentsEndpoint = "api/assignments";
    private const string AcceptancesEndpoint = "api/acceptances";
    private const string SubmissionsEndpoint = "api/submissions";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters =
        {
            new JsonStringEnumConverter<UserRole>(allowIntegerValues: false),
            new JsonStringEnumConverter<SubmissionReviewStatus>(allowIntegerValues: false)
        }
    };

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
        using var response = await httpClient.PostAsJsonAsync(AssignmentsEndpoint, request, JsonOptions, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            var created = await response.Content.ReadFromJsonAsync<AssignmentResponse>(JsonOptions, cancellationToken);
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
            var items = await response.Content.ReadFromJsonAsync<List<AssignmentListItemResponse>>(JsonOptions, cancellationToken)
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
        using var response = await httpClient.PostAsJsonAsync(AcceptancesEndpoint, request, JsonOptions, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            var accepted = await response.Content.ReadFromJsonAsync<AssignmentAcceptanceResponse>(JsonOptions, cancellationToken);
            return new AssignmentAcceptanceResult(true, accepted, null);
        }

        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            var conflict = await response.Content.ReadFromJsonAsync<AcceptanceErrorResponse>(JsonOptions, cancellationToken);
            if (conflict is not null)
            {
                return new AssignmentAcceptanceResult(false, null, conflict.Message, conflict.ErrorCode);
            }
        }

        var errorMessage = await ReadErrorMessageAsync(response, cancellationToken);
        return new AssignmentAcceptanceResult(false, null, errorMessage);
    }

    /// <summary>Submits a repository URL for an assignment.</summary>
    public async Task<StudentSubmissionResult> SubmitAssignmentAsync(
        SubmitAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(SubmissionsEndpoint, request, JsonOptions, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            var created = await response.Content.ReadFromJsonAsync<SubmissionResponse>(JsonOptions, cancellationToken);
            return new StudentSubmissionResult(true, created, null);
        }

        var errorMessage = await ReadErrorMessageAsync(response, cancellationToken);
        return new StudentSubmissionResult(false, null, errorMessage);
    }

    /// <summary>Retrieves the latest submission and due-date timeliness status for a student and assignment.</summary>
    public async Task<StudentSubmissionResult> GetLatestSubmissionAsync(
        Guid studentId,
        Guid assignmentId,
        CancellationToken cancellationToken)
    {
        var url = $"{SubmissionsEndpoint}/latest?studentId={studentId}&assignmentId={assignmentId}";
        using var response = await httpClient.GetAsync(url, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            var latest = await response.Content.ReadFromJsonAsync<SubmissionResponse>(JsonOptions, cancellationToken);
            return new StudentSubmissionResult(true, latest, null);
        }

        var errorMessage = await ReadErrorMessageAsync(response, cancellationToken);
        return new StudentSubmissionResult(false, null, errorMessage);
    }

    /// <summary>Lists all submissions for a specific assignment for instructor review.</summary>
    public async Task<AssignmentSubmissionsListResult> GetAssignmentSubmissionsAsync(
        Guid assignmentId,
        CancellationToken cancellationToken)
    {
        var url = $"{AssignmentsEndpoint}/{assignmentId}/submissions";
        using var response = await httpClient.GetAsync(url, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            var items = await response.Content.ReadFromJsonAsync<List<AssignmentSubmissionListItemResponse>>(
                JsonOptions,
                cancellationToken) ?? [];
            return new AssignmentSubmissionsListResult(true, items, null);
        }

        var errorMessage = await ReadErrorMessageAsync(response, cancellationToken);
        return new AssignmentSubmissionsListResult(false, [], errorMessage);
    }

    /// <summary>Marks a submission as Reviewed on behalf of an instructor.</summary>
    public async Task<StudentSubmissionResult> MarkSubmissionReviewedAsync(
        Guid submissionId,
        ReviewSubmissionRequest request,
        CancellationToken cancellationToken)
    {
        var url = $"{SubmissionsEndpoint}/{submissionId}/review";
        using var message = new HttpRequestMessage(HttpMethod.Patch, url)
        {
            Content = JsonContent.Create(request, options: JsonOptions)
        };
        using var response = await httpClient.SendAsync(message, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            var updated = await response.Content.ReadFromJsonAsync<SubmissionResponse>(JsonOptions, cancellationToken);
            return new StudentSubmissionResult(true, updated, null);
        }

        var errorMessage = await ReadErrorMessageAsync(response, cancellationToken);
        return new StudentSubmissionResult(false, null, errorMessage);
    }

    /// <summary>Retrieves chronological history entries for a specific submission.</summary>
    public async Task<SubmissionHistoryResult> GetSubmissionHistoryAsync(
        Guid submissionId,
        CancellationToken cancellationToken)
    {
        var url = $"{SubmissionsEndpoint}/{submissionId}/history";
        using var response = await httpClient.GetAsync(url, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            var entries = await response.Content.ReadFromJsonAsync<List<SubmissionHistoryEntryResponse>>(
                JsonOptions,
                cancellationToken) ?? [];
            return new SubmissionHistoryResult(true, entries, null);
        }

        var errorMessage = await ReadErrorMessageAsync(response, cancellationToken);
        return new SubmissionHistoryResult(false, [], errorMessage);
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
