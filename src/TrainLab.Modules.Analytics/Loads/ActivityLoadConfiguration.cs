using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TrainLab.Modules.Analytics.Loads;

public class ActivityLoadConfiguration : IEntityTypeConfiguration<ActivityLoad>
{
    public void Configure(EntityTypeBuilder<ActivityLoad> builder)
    {
        builder.ToTable("activity_loads");
        builder.HasKey(l => l.ActivityId);

        builder.Property(l => l.Sport).HasMaxLength(50);
        builder.Property(l => l.LoadMethod).HasConversion<string>().HasMaxLength(20);

        // The PMC sums load per user per day.
        builder.HasIndex(l => new { l.UserId, l.Date });
    }
}
