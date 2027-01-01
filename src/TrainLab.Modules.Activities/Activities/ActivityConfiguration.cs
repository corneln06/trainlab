using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TrainLab.Modules.Activities.Activities;

public class ActivityConfiguration : IEntityTypeConfiguration<Activity>
{
    public void Configure(EntityTypeBuilder<Activity> builder)
    {
        builder.ToTable("activities");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Sport).HasMaxLength(50);
        builder.Property(a => a.SubSport).HasMaxLength(50);
        builder.Property(a => a.Source).HasMaxLength(20).HasDefaultValue("FitFile");
        builder.Property(a => a.ExternalId).HasMaxLength(50);

        // One activity per uploaded file: a retried import job can't create a duplicate.
        builder.HasIndex(a => a.RawFileId)
            .IsUnique()
            .HasDatabaseName("ux_activities_raw_file_id");

        // One activity per external id: syncing Strava twice can't create a duplicate.
        builder.HasIndex(a => new { a.UserId, a.Source, a.ExternalId })
            .IsUnique()
            .HasFilter("external_id IS NOT NULL")
            .HasDatabaseName("ux_activities_user_source_external_id");

        // The activity list: "my activities, newest first".
        builder.HasIndex(a => new { a.UserId, a.StartedAt });
    }
}