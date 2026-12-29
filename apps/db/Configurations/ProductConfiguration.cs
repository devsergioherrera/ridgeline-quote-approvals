using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Ridgeline.Domain.Catalog;

namespace Ridgeline.Persistence.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("PRODUCT");
        builder.HasKey(entity => entity.PartNumber).HasName("PK_PRODUCT");
        builder.Property(entity => entity.PartNumber).HasColumnName("PART_NUMBER");
        builder.Property(entity => entity.Description).HasColumnName("DESCRIPTION");
        builder.Property(entity => entity.Unit).HasColumnName("UNIT");
        builder.Property(entity => entity.ListPrice).HasColumnName("LIST_PRICE");
        builder.Property(entity => entity.IsActive).HasColumnName("IS_ACTIVE");
        builder.Property(entity => entity.ReplacedBy).HasColumnName("REPLACED_BY");
    }
}
