using AssignmentWorkflow.Data;
using AssignmentWorkflow.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace AssignmentWorkflow.Tests;

public sealed class DatabaseModelTests
{
    private AssignmentDbContext CreateContext()
    {
        // Only model and SQL generation are tested; this never connects to a server.
        var options = new DbContextOptionsBuilder<AssignmentDbContext>()
            .UseSqlServer("Server=localhost;Database=ModelOnly;Integrated Security=true;TrustServerCertificate=true")
            .Options;
        return new AssignmentDbContext(options);
    }

    [Fact]
    public void MappingRequiresRoleAndLimitsName()
    {
        using var context = CreateContext();
        var entity = context.Model.FindEntityType(typeof(User))!;
        Assert.Equal("Users", entity.GetTableName());
        Assert.Equal(nameof(User.UserId), Assert.Single(entity.FindPrimaryKey()!.Properties).Name);
        Assert.Equal(User.MaximumNameLength, entity.FindProperty(nameof(User.Name))!.GetMaxLength());
        var role = entity.FindProperty(nameof(User.Role))!;
        Assert.False(role.IsNullable);
        var converter = role.GetTypeMapping().Converter!;
        Assert.Equal(1, converter.ConvertToProvider(UserRole.Instructor));
        Assert.Equal(2, converter.ConvertToProvider(UserRole.Student));
        Assert.Equal(UserRole.Student, converter.ConvertFromProvider(2));
    }

    [Fact]
    public void InitialMigrationIncludesDatabaseRoleConstraint()
    {
        using var context = CreateContext();
        var script = context.GetService<IMigrator>().GenerateScript();
        Assert.Contains("CREATE TABLE [Users]", script);
        Assert.Contains("[Role] int NOT NULL", script);
        Assert.Contains("CK_Users_Role", script);
        Assert.Contains("[Role] IN (1, 2)", script);
    }

    [Fact]
    public void SnapshotMatchesCurrentModel()
    {
        using var context = CreateContext();
        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public void MappingConfiguresAssignmentsTableAndLengths()
    {
        using var context = CreateContext();
        var entity = context.Model.FindEntityType(typeof(Assignment))!;
        Assert.Equal("Assignments", entity.GetTableName());
        Assert.Equal(nameof(Assignment.AssignmentId), Assert.Single(entity.FindPrimaryKey()!.Properties).Name);
        Assert.Equal(Assignment.MaximumNameLength, entity.FindProperty(nameof(Assignment.Name))!.GetMaxLength());
        Assert.Equal(Assignment.MaximumDescriptionLength, entity.FindProperty(nameof(Assignment.Description))!.GetMaxLength());
        Assert.Single(entity.GetForeignKeys());
    }

    [Fact]
    public void MappingConfiguresStudentRepositoriesTableAndForeignKeys()
    {
        using var context = CreateContext();
        var entity = context.Model.FindEntityType(typeof(StudentRepository))!;
        Assert.Equal("StudentRepositories", entity.GetTableName());
        Assert.Equal(
            nameof(StudentRepository.StudentRepositoryId),
            Assert.Single(entity.FindPrimaryKey()!.Properties).Name);
        Assert.Equal(
            StudentRepository.MaximumRepositoryNameLength,
            entity.FindProperty(nameof(StudentRepository.RepositoryName))!.GetMaxLength());
        Assert.Equal(2, entity.GetForeignKeys().Count());
    }

    [Fact]
    public void MappingEnforcesUniqueStudentAssignmentIndex()
    {
        using var context = CreateContext();
        var entity = context.Model.FindEntityType(typeof(StudentRepository))!;
        var uniqueIndex = entity.GetIndexes().SingleOrDefault(index =>
            index.IsUnique &&
            index.Properties.Select(property => property.Name).SequenceEqual(
                [nameof(StudentRepository.StudentId), nameof(StudentRepository.AssignmentId)]));
        Assert.NotNull(uniqueIndex);
    }

    [Fact]
    public void MappingConfiguresNotificationsTableAndForeignKeys()
    {
        using var context = CreateContext();
        var entity = context.Model.FindEntityType(typeof(Notification))!;
        Assert.Equal("Notifications", entity.GetTableName());
        Assert.Equal(
            nameof(Notification.NotificationId),
            Assert.Single(entity.FindPrimaryKey()!.Properties).Name);
        Assert.Equal(
            Notification.MaximumMessageLength,
            entity.FindProperty(nameof(Notification.Message))!.GetMaxLength());
        Assert.Equal(2, entity.GetForeignKeys().Count());
    }

    [Fact]
    public void MappingConfiguresSubmissionsTableConstraintsAndImmutability()
    {
        using var context = CreateContext();
        var entity = context.Model.FindEntityType(typeof(Submission))!;
        Assert.Equal("Submissions", entity.GetTableName());
        Assert.Equal(
            nameof(Submission.SubmissionId),
            Assert.Single(entity.FindPrimaryKey()!.Properties).Name);
        Assert.Equal(
            Submission.MaximumRepositoryUrlLength,
            entity.FindProperty(nameof(Submission.RepositoryUrl))!.GetMaxLength());
        Assert.Equal(
            PropertySaveBehavior.Throw,
            entity.FindProperty(nameof(Submission.SubmittedAtUtc))!.GetAfterSaveBehavior());
        Assert.Equal(2, entity.GetForeignKeys().Count());
    }
}
