using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Ridgeline.Domain.Quotes;

namespace Ridgeline.Persistence.Configurations;

public sealed class QuoteLineConfiguration : IEntityTypeConfiguration<QuoteLine>
{
    public void Configure(EntityTypeBuilder<QuoteLine> builder)
    {
        builder.ToTable("QUOTE_LINE");
        builder.HasKey(entity => entity.Id).HasName("PK_QUOTE_LINE");
        builder.Property<Guid>("QuoteId").HasColumnName("QUOTE_ID");
        builder.Property(entity => entity.Id).HasColumnName("ID");
        builder.Property(entity => entity.Line).HasColumnName("LINE_NUMBER");
        builder.Property(entity => entity.PartNumber).HasColumnName("PART_NUMBER");
        builder.Property(entity => entity.Description).HasColumnName("DESCRIPTION");
        builder.Property(entity => entity.Quantity).HasColumnName("QUANTITY");
        builder.Property(entity => entity.Unit).HasColumnName("UNIT");
        builder.Property(entity => entity.ExtractionConfidence).HasColumnName("EXTRACTION_CONFIDENCE");
        builder.Property(entity => entity.ListPrice).HasColumnName("LIST_PRICE");
        builder.Property(entity => entity.UnitPrice).HasColumnName("UNIT_PRICE");
        builder.Property(entity => entity.PriceSource).HasColumnName("PRICE_SOURCE");
        builder.Property(entity => entity.StockStatus).HasColumnName("STOCK_STATUS");
        builder.Property(entity => entity.StockTotal).HasColumnName("STOCK_TOTAL");
        builder.Property(entity => entity.StockAsOf).HasColumnName("STOCK_AS_OF");
    }
}
