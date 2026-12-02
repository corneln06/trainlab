using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TrainLab.Modules.Import.Uploads;

public class ImportJobConfiguration : IEntityTypeConfiguration<ImportJob>
{
    public void Configure(EntityTypeBuilder<ImportJob> builder)
    {
        builder.ToTable("import_jobs");
        builder.HasKey(p => p.Id);
        
        builder.HasOne<RawFile>().WithMany().HasForeignKey(z => z.RawFileId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);


        builder.Property(j => j.Error);
        builder.HasIndex(j => new { j.Status, j.CreatedAt });
    }
}