using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TrainLab.Modules.Activities.Activities;

public class ActivitySampleConfiguration : IEntityTypeConfiguration<ActivitySample>
{
    public void Configure(EntityTypeBuilder<ActivitySample> builder)
    {
        // A TimescaleDB hypertable partitioned by "time" (see the migration's raw SQL).
        // Every unique index on a hypertable must contain the time column,
        // which is why the key is (activity_id, time).
        builder.ToTable("activity_samples");
        builder.HasKey(s => new { s.ActivityId, s.Time });

        builder.HasOne<Activity>()
            .WithMany()
            .HasForeignKey(s => s.ActivityId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
