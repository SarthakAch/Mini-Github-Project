using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace AssignmentWorkflow.Data.Migrations;

/// <summary>The model snapshot for the initial users migration.</summary>
[DbContext(typeof(AssignmentDbContext))]
public sealed class AssignmentDbContextModelSnapshot : ModelSnapshot
{
    /// <summary>Builds the current snapshot.</summary>
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        SubmissionHistoryV7Model.Build(modelBuilder);
    }
}
