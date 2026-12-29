using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Ridgeline.Persistence.Configurations;

public sealed class ErpExportConfiguration : IEntityTypeConfiguration<ErpExport>
{
    public void Configure(EntityTypeBuilder<ErpExport> builder)
    {
        builder.ToTable("ERP_EXPORT");
        builder.HasKey(entity => entity.Id).HasName("PK_ERP_EXPORT");
        builder.HasIndex(entity => entity.ExportedAt).IsUnique().HasDatabaseName("UQ_ERP_EXPORT_EXPORTED_AT");
        builder.Property(entity => entity.Id).HasColumnName("ID");
        builder.Property(entity => entity.ExportedAt).HasColumnName("EXPORTED_AT");
        builder.Property(entity => entity.SyncedAt).HasColumnName("SYNCED_AT");
    }
}
