using Microsoft.EntityFrameworkCore;

using TrainLab.Modules.Activities.Activities;

namespace TrainLab.Modules.Activities.Persistence;

public class ActivitiesDbContext(DbContextOptions<ActivitiesDbContext> options) : DbContext(options)
{
    public const string Schema = "activities";

    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<ActivitySample> ActivitySamples => Set<ActivitySample>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasPostgresExtension("timescaledb");
        modelBuilder.HasPostgresExtension("postgis");

        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ActivitiesDbContext).Assembly);
    }
}
