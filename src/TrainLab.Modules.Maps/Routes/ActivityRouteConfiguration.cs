using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TrainLab.Modules.Maps.Routes;

public class ActivityRouteConfiguration : IEntityTypeConfiguration<ActivityRoute>
{
    public void Configure(EntityTypeBuilder<ActivityRoute> builder)
    {
        builder.ToTable("activity_routes");
        builder.HasKey(r => r.ActivityId);

        builder.Property(r => r.Sport).HasMaxLength(50);
        builder.Property(r => r.Path).HasColumnType("geometry(LineString,4326)");

        builder.HasIndex(r => r.UserId);
        // Spatial index, for "routes in this map area" queries later.
        builder.HasIndex(r => r.Path).HasMethod("gist");
    }
}
