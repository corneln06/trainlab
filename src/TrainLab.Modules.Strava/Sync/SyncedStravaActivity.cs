using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TrainLab.Modules.Strava.Sync;

public enum StravaSyncOutcome
{
    /// <summary>Downloaded and handed to the Activities module.</summary>
    Imported,

    /// <summary>Already in TrainLab from another source (usually the Garmin FIT file).</summary>
    Duplicate,

    /// <summary>Entered by hand on Strava: no recorded data to analyse.</summary>
    Manual,

    Failed,
}

/// <summary>What happened to one Strava activity, so it's never downloaded twice.</summary>
public class SyncedStravaActivity
{
    public long StravaActivityId { get; set; }
    public Guid UserId { get; set; }

    public required string Name { get; set; }
    public required string SportType { get; set; }
    public DateTimeOffset StartedAt { get; set; }

    public StravaSyncOutcome Outcome { get; set; }
    public string? Error { get; set; }
    public DateTimeOffset SyncedAt { get; set; }
}

public class SyncedStravaActivityConfiguration : IEntityTypeConfiguration<SyncedStravaActivity>
{
    public void Configure(EntityTypeBuilder<SyncedStravaActivity> builder)
    {
        builder.ToTable("synced_activities");
        builder.HasKey(a => a.StravaActivityId);
        builder.Property(a => a.StravaActivityId).ValueGeneratedNever();
        builder.HasIndex(a => new { a.UserId, a.StartedAt });

        builder.Property(a => a.Name).HasMaxLength(300);
        builder.Property(a => a.SportType).HasMaxLength(50);
        builder.Property(a => a.Outcome).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.Error).HasMaxLength(500);
    }
}
