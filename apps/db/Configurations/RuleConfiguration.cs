using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Ridgeline.Domain.Rules;

namespace Ridgeline.Persistence.Configurations;

public sealed class RuleConfiguration : IEntityTypeConfiguration<Rule>
{
    public void Configure(EntityTypeBuilder<Rule> builder)
    {
        builder.ToTable("RULE");
        builder.HasKey(entity => entity.Id).HasName("PK_RULE");
        // Explicit because EF does not infer auto-increment for a typed key.
        builder.Property(entity => entity.Id).ValueGeneratedOnAdd().UseAutoincrement();
        builder.HasMany(entity => entity.Conditions).WithOne().HasForeignKey("RuleId").IsRequired()
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("FK_RULE_CONDITION_RULE");
        builder.Property(entity => entity.Id).HasColumnName("ID");
        builder.Property(entity => entity.Name).HasColumnName("NAME");
        builder.Property(entity => entity.Kind).HasColumnName("KIND");
        builder.Property(entity => entity.Priority).HasColumnName("PRIORITY");
        builder.Property(entity => entity.RequiredRole).HasColumnName("REQUIRED_ROLE");
        builder.Property(entity => entity.FlagKind).HasColumnName("FLAG_KIND");
        builder.Property(entity => entity.IsActive).HasColumnName("IS_ACTIVE");
    }
}
