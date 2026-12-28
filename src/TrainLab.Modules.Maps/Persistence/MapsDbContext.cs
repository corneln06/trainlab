using Microsoft.EntityFrameworkCore;

using TrainLab.Modules.Maps.Routes;

namespace TrainLab.Modules.Maps.Persistence;

public class MapsDbContext(DbContextOptions<MapsDbContext> options) : DbContext(options)
{
    public const string Schema = "maps";

    public DbSet<ActivityRoute> ActivityRoutes => Set<ActivityRoute>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasPostgresExtension("postgis");
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MapsDbContext).Assembly);
    }
}
