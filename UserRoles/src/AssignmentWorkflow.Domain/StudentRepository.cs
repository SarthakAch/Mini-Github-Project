using System.Text;

namespace AssignmentWorkflow.Domain;

/// <summary>Represents a student's accepted assignment and its linked repository record.</summary>
public sealed class StudentRepository
{
    /// <summary>The maximum number of characters allowed in a generated repository name.</summary>
    public const int MaximumRepositoryNameLength = 200;

    // Required by EF Core when materializing a stored repository record.
    private StudentRepository() { }

    /// <summary>Creates a repository record linking a student and an assignment.</summary>
    /// <param name="student">The user accepting the assignment; must have the Student role.</param>
    /// <param name="assignment">The assignment being accepted.</param>
    /// <param name="acceptedAtUtc">The UTC timestamp when the assignment was accepted.</param>
    /// <exception cref="ArgumentNullException">The student or assignment is null.</exception>
    /// <exception cref="UnauthorizedAccessException">The user is not a student.</exception>
    public StudentRepository(User student, Assignment assignment, DateTimeOffset acceptedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(student);
        ArgumentNullException.ThrowIfNull(assignment);

        if (student.Role != UserRole.Student)
        {
            throw new UnauthorizedAccessException("Only users with the Student role can accept assignments.");
        }

        StudentRepositoryId = Guid.NewGuid();
        StudentId = student.UserId;
        AssignmentId = assignment.AssignmentId;
        RepositoryName = BuildRepositoryName(assignment.Name, student.Name);
        AcceptedAtUtc = acceptedAtUtc;
    }

    /// <summary>The unique repository record identifier.</summary>
    public Guid StudentRepositoryId { get; private set; }

    /// <summary>The identifier of the student who accepted the assignment.</summary>
    public Guid StudentId { get; private set; }

    /// <summary>The identifier of the accepted assignment.</summary>
    public Guid AssignmentId { get; private set; }

    /// <summary>The generated repository name linking the assignment and student.</summary>
    public string RepositoryName { get; private set; } = string.Empty;

    /// <summary>The UTC timestamp when the student accepted the assignment.</summary>
    public DateTimeOffset AcceptedAtUtc { get; private set; }

    private static string BuildRepositoryName(string assignmentName, string studentName)
    {
        var combined = $"{Slugify(assignmentName)}-{Slugify(studentName)}";
        if (combined.Length > MaximumRepositoryNameLength)
        {
            return combined[..MaximumRepositoryNameLength].TrimEnd('-');
        }

        return combined;
    }

    private static string Slugify(string value)
    {
        var builder = new StringBuilder(value.Length);
        var previousWasDash = false;

        foreach (var ch in value.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(ch))
            {
                builder.Append(ch);
                previousWasDash = false;
            }
            else if (!previousWasDash && builder.Length > 0)
            {
                builder.Append('-');
                previousWasDash = true;
            }
        }

        var slug = builder.ToString().TrimEnd('-');
        if (slug.Length == 0)
        {
            return "item";
        }

        return slug;
    }
}
