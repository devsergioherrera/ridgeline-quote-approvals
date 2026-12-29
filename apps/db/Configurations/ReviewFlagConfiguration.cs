using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;

namespace Ridgeline.Persistence.Configurations;

public sealed class ReviewFlagConfiguration : IEntityTypeConfiguration<ReviewFlag>
{
    public void Configure(EntityTypeBuilder<ReviewFlag> builder)
    {
        builder.ToTable("REVIEW_FLAG");
        builder.HasKey(entity => entity.Id).HasName("PK_REVIEW_FLAG");
        builder.Ignore(entity => entity.IsOpen);
        builder.Property<Guid>("QuoteId").HasColumnName("QUOTE_ID");
        builder.HasOne<Rule>().WithMany().HasForeignKey(entity => entity.RuleId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_REVIEW_FLAG_RULE");
        builder.Property(entity => entity.Id).HasColumnName("ID");
        builder.Property(entity => entity.Kind).HasColumnName("KIND");
        builder.Property(entity => entity.Line).HasColumnName("LINE_NUMBER");
        builder.Property(entity => entity.Reason).HasColumnName("REASON");
        builder.Property(entity => entity.RuleId).HasColumnName("RULE_ID");
        builder.Property(entity => entity.RaisedAt).HasColumnName("RAISED_AT");
        builder.Property(entity => entity.ResolvedBy).HasColumnName("RESOLVED_BY");
        builder.Property(entity => entity.ResolvedAt).HasColumnName("RESOLVED_AT");
    }
}
