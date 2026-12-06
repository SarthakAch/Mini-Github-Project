namespace AssignmentWorkflow.Api;

/// <summary>Configuration for the registration administrator credential.</summary>
public sealed class AdminAccessOptions
{
    /// <summary>The configuration section containing this credential.</summary>
    public const string SectionName = "RegistrationAdmin";

    /// <summary>The request header used to supply the credential.</summary>
    public const string HeaderName = "X-Registration-Key";

    /// <summary>The secret loaded from environment or another secure configuration source.</summary>
    public string Key { get; set; } = string.Empty;
}
