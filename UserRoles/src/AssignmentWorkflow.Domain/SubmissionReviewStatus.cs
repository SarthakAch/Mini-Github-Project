namespace AssignmentWorkflow.Domain;

/// <summary>Review lifecycle state of a student assignment submission.</summary>
public enum SubmissionReviewStatus
{
    /// <summary>The submission has not yet been reviewed by an instructor.</summary>
    Pending = 1,

    /// <summary>An instructor has reviewed the submission.</summary>
    Reviewed = 2
}
