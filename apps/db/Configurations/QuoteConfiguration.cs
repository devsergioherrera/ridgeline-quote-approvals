using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;

namespace Ridgeline.Persistence.Configurations;

public sealed class QuoteConfiguration : IEntityTypeConfiguration<Quote>
{
    public void Configure(EntityTypeBuilder<Quote> builder)
    {
        builder.ToTable("QUOTE");
        builder.HasKey(entity => entity.Id).HasName("PK_QUOTE");
        builder.Property(entity => entity.Id).ValueGeneratedNever();
        builder.Property(entity => entity.Version).IsConcurrencyToken();
        builder.Ignore(entity => entity.EffectiveDiscountPct);
        builder.Ignore(entity => entity.HasOpenFlags);
        builder.HasIndex(entity => entity.DraftId).IsUnique().HasDatabaseName("UQ_QUOTE_DRAFT_ID");
        builder.HasIndex(entity => entity.Fingerprint).HasDatabaseName("IX_QUOTE_FINGERPRINT");
        builder.HasIndex(entity => entity.Status).HasDatabaseName("IX_QUOTE_STATUS");
        builder.HasMany(entity => entity.Lines).WithOne().HasForeignKey("QuoteId").IsRequired()
            .HasConstraintName("FK_QUOTE_LINE_QUOTE");
        builder.HasMany(entity => entity.Flags).WithOne().HasForeignKey("QuoteId").IsRequired()
            .HasConstraintName("FK_REVIEW_FLAG_QUOTE");
        builder.HasMany(entity => entity.Steps).WithOne().HasForeignKey("QuoteId").IsRequired()
            .HasConstraintName("FK_APPROVAL_STEP_QUOTE");
        builder.HasMany(entity => entity.AuditEntries).WithOne().HasForeignKey("QuoteId").IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_AUDIT_ENTRY_QUOTE");
        builder.HasOne<Rule>().WithMany().HasForeignKey(entity => entity.RuleId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_QUOTE_RULE");
        builder.Property(entity => entity.Id).HasColumnName("ID");
        builder.Property(entity => entity.DraftId).HasColumnName("DRAFT_ID");
        builder.Property(entity => entity.RfqId).HasColumnName("RFQ_ID");
        builder.Property(entity => entity.CustomerId).HasColumnName("CUSTOMER_ID");
        builder.Property(entity => entity.PreparedBy).HasColumnName("PREPARED_BY");
        builder.Property(entity => entity.ProposedDiscountPct).HasColumnName("PROPOSED_DISCOUNT_PCT");
        builder.Property(entity => entity.Fingerprint).HasColumnName("FINGERPRINT");
        builder.Property(entity => entity.DraftCreatedAt).HasColumnName("DRAFT_CREATED_AT");
        builder.Property(entity => entity.ReceivedAt).HasColumnName("RECEIVED_AT");
        builder.Property(entity => entity.CompletedAt).HasColumnName("COMPLETED_AT");
        builder.Property(entity => entity.Status).HasColumnName("STATUS");
        builder.Property(entity => entity.ListTotal).HasColumnName("LIST_TOTAL");
        builder.Property(entity => entity.NetTotal).HasColumnName("NET_TOTAL");
        builder.Property(entity => entity.RequiredRole).HasColumnName("REQUIRED_ROLE");
        builder.Property(entity => entity.ApproverId).HasColumnName("APPROVER_ID");
        builder.Property(entity => entity.RuleId).HasColumnName("RULE_ID");
        builder.Property(entity => entity.DuplicateOf).HasColumnName("DUPLICATE_OF");
        builder.Property(entity => entity.Version).HasColumnName("VERSION");
    }
}
