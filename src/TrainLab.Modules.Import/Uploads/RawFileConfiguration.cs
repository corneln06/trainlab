using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TrainLab.Modules.Import.Uploads;

public class RawFileConfiguration : IEntityTypeConfiguration<RawFile>
{
    public void Configure(EntityTypeBuilder<RawFile> builder)
    {
        builder.ToTable("raw_files");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.OriginalFileName).HasMaxLength(255);
        builder.Property(p => p.Sha256).HasMaxLength(64);
        builder.Property(p => p.StorageKey).HasMaxLength(64);
        
        builder.HasIndex(p => new {p.UserId, p.Sha256}).IsUnique().HasDatabaseName("ux_raw_files_user_id_sha256");
    }
}