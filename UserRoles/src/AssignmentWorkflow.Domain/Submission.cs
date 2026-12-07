namespace AssignmentWorkflow.Domain;

/// <summary>A student's repository URL submission for an assignment with an immutable timestamp.</summary>
public sealed class Submission
{
    /// <summary>The maximum number of characters allowed in a submitted repository URL.</summary>
    public const int MaximumRepositoryUrlLength = 500;

    // Required by EF Core when materializing a stored submission.
    private Submission() { }

    /// <summary>Creates a validated submission with an immutable UTC timestamp and timeliness evaluation.</summary>
    /// <param name="student">The user submitting work; must have the Student role.</param>
    /// <param name="assignment">The target assignment.</param>
    /// <param name="repositoryUrl">An absolute http or https URL to the student's repository.</param>
    /// <param name="submittedAtUtc">The UTC timestamp captured when the submission was received.</param>
    /// <exception cref="ArgumentNullException">The student or assignment is null.</exception>
    /// <exception cref="UnauthorizedAccessException">The user is not a student.</exception>
    /// <exception cref="ArgumentException">The repository URL or timestamp is invalid.</exception>
    public Submission(
        User student,
        Assignment assignment,
        string repositoryUrl,
        DateTimeOffset submittedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(student);
        ArgumentNullException.ThrowIfNull(assignment);

        if (student.Role != UserRole.Student)
        {
            throw new UnauthorizedAccessException("Only users with the Student role can submit assignments.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(repositoryUrl);
        var trimmedUrl = repositoryUrl.Trim();
        if (trimmedUrl.Length > MaximumRepositoryUrlLength)
        {
            throw new ArgumentException(
                $"Repository URL must be at most {MaximumRepositoryUrlLength} characters.",
                nameof(repositoryUrl));
        }

        if (!Uri.TryCreate(trimmedUrl, UriKind.Absolute, out var parsedUri)
            || (parsedUri.Scheme != Uri.UriSchemeHttp && parsedUri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException(
                "Repository URL must be a valid absolute http or https URL.",
                nameof(repositoryUrl));
        }

        if (submittedAtUtc == default)
        {
            throw new ArgumentException("A valid submission timestamp is required.", nameof(submittedAtUtc));
        }

        SubmissionId = Guid.NewGuid();
        StudentId = student.UserId;
        AssignmentId = assignment.AssignmentId;
        RepositoryUrl = trimmedUrl;
        SubmittedAtUtc = submittedAtUtc;
        IsLate = EvaluateIsLate(submittedAtUtc, assignment.DueDate);
        Status = SubmissionReviewStatus.Pending;
    }

    /// <summary>The unique submission identifier.</summary>
    public Guid SubmissionId { get; private set; }

    /// <summary>The identifier of the student who submitted the work.</summary>
    public Guid StudentId { get; private set; }

    /// <summary>The identifier of the assignment being submitted.</summary>
    public Guid AssignmentId { get; private set; }

    /// <summary>The validated repository URL submitted by the student.</summary>
    public string RepositoryUrl { get; private set; } = string.Empty;

    /// <summary>The immutable UTC timestamp recorded when the submission was received.</summary>
    public DateTimeOffset SubmittedAtUtc { get; private set; }

    /// <summary>True when submitted after the assignment due date.</summary>
    public bool IsLate { get; private set; }

    /// <summary>Current instructor review status.</summary>
    public SubmissionReviewStatus Status { get; private set; }

    /// <summary>Computed timeliness classification relative to the assignment due date.</summary>
    public SubmissionTimeliness Timeliness => IsLate ? SubmissionTimeliness.Late : SubmissionTimeliness.OnTime;

    /// <summary>Marks this submission as reviewed by an instructor.</summary>
    public void MarkReviewed()
    {
        Status = SubmissionReviewStatus.Reviewed;
    }

    /// <summary>Compares a UTC submission timestamp against an assignment calendar due date.</summary>
    public static bool EvaluateIsLate(DateTimeOffset submittedAtUtc, DateOnly dueDate)
    {
        var submittedDate = DateOnly.FromDateTime(submittedAtUtc.UtcDateTime);
        return submittedDate > dueDate;
    }
}
