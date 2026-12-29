using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Ridgeline.Domain.Catalog;

namespace Ridgeline.Persistence.Configurations;

public sealed class ContractPriceConfiguration : IEntityTypeConfiguration<ContractPrice>
{
    public void Configure(EntityTypeBuilder<ContractPrice> builder)
    {
        builder.ToTable("CONTRACT_PRICE");
        builder.HasKey(entity => new { entity.CustomerId, entity.PartNumber, entity.ValidFrom }).HasName("PK_CONTRACT_PRICE");
        builder.HasOne<Customer>().WithMany().HasForeignKey(entity => entity.CustomerId)
            .HasConstraintName("FK_CONTRACT_PRICE_CUSTOMER");
        builder.HasOne<Product>().WithMany().HasForeignKey(entity => entity.PartNumber)
            .HasConstraintName("FK_CONTRACT_PRICE_PRODUCT");
        builder.Property(entity => entity.CustomerId).HasColumnName("CUSTOMER_ID");
        builder.Property(entity => entity.PartNumber).HasColumnName("PART_NUMBER");
        builder.Property(entity => entity.Price).HasColumnName("PRICE");
        builder.Property(entity => entity.ValidFrom).HasColumnName("VALID_FROM");
        builder.Property(entity => entity.ValidTo).HasColumnName("VALID_TO");
    }
}
