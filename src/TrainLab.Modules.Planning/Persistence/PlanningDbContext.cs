using Microsoft.EntityFrameworkCore;

using TrainLab.Modules.Planning.Workouts;

namespace TrainLab.Modules.Planning.Persistence;

public class PlanningDbContext(DbContextOptions<PlanningDbContext> options) : DbContext(options)
{
    public const string Schema = "planning";

    public DbSet<PlannedWorkout> PlannedWorkouts => Set<PlannedWorkout>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PlanningDbContext).Assembly);
    }
}