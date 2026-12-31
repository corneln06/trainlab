using Microsoft.EntityFrameworkCore;

using TrainLab.Modules.Strava.Connections;
using TrainLab.Modules.Strava.Sync;

namespace TrainLab.Modules.Strava.Persistence;

public class StravaDbContext(DbContextOptions<StravaDbContext> options) : DbContext(options)
{
    public const string Schema = "strava";

    public DbSet<StravaConnection> Connections => Set<StravaConnection>();
    public DbSet<SyncedStravaActivity> SyncedActivities => Set<SyncedStravaActivity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(StravaDbContext).Assembly);
    }
}
