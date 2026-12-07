namespace AssignmentWorkflow.Domain;

/// <summary>Indicates whether a submission occurred on or before the assignment due date.</summary>
public enum SubmissionTimeliness
{
    /// <summary>Submitted on or before the assignment due date.</summary>
    OnTime = 1,

    /// <summary>Submitted after the assignment due date.</summary>
    Late = 2
}
