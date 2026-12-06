namespace AssignmentWorkflow.Domain;

/// <summary>The two roles supported by the assignment workflow.</summary>
public enum UserRole
{
    /// <summary>A user who creates assignments and reviews submissions.</summary>
    Instructor = 1,

    /// <summary>A user who accepts assignments and submits work.</summary>
    Student = 2
}
