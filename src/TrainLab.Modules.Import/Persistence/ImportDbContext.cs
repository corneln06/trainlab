using Microsoft.EntityFrameworkCore;

using TrainLab.Modules.Import.Uploads;

namespace TrainLab.Modules.Import.Persistence;

public class ImportDbContext(DbContextOptions<ImportDbContext> options) : DbContext(options)
{
    public const string Schema = "import";
    public DbSet<RawFile> RawFiles => Set<RawFile>();
    public DbSet<ImportJob> ImportJobs => Set<ImportJob>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ImportDbContext).Assembly);
    }
}