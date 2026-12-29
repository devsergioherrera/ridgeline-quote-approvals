using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Rules;

namespace Ridgeline.Persistence.Configurations;

public sealed class RuleConditionConfiguration : IEntityTypeConfiguration<RuleCondition>
{
    public void Configure(EntityTypeBuilder<RuleCondition> builder)
    {
        builder.ToTable("RULE_CONDITION");
        builder.HasKey(entity => entity.Id).HasName("PK_RULE_CONDITION");
        builder.Property<RuleId>("RuleId").HasColumnName("RULE_ID");
        builder.Property(entity => entity.Id).HasColumnName("ID");
        builder.Property(entity => entity.Metric).HasColumnName("METRIC");
        builder.Property(entity => entity.Comparison).HasColumnName("COMPARISON");
        builder.Property(entity => entity.Value).HasColumnName("VALUE");
    }
}
