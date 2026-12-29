using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Ridgeline.Domain.Catalog;

namespace Ridgeline.Persistence.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("CUSTOMER");
        builder.HasKey(entity => entity.Id).HasName("PK_CUSTOMER");
        builder.Property(entity => entity.Id).HasColumnName("ID");
        builder.Property(entity => entity.Name).HasColumnName("NAME");
        builder.Property(entity => entity.Region).HasColumnName("REGION");
        builder.Property(entity => entity.PricingTier).HasColumnName("PRICING_TIER");
    }
}
