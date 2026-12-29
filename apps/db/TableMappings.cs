using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ridgeline.Domain.Auditing;
using Ridgeline.Domain.Catalog;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;

namespace Ridgeline.Persistence;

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

public sealed class ApprovalStepConfiguration : IEntityTypeConfiguration<ApprovalStep>
{
    public void Configure(EntityTypeBuilder<ApprovalStep> builder)
    {
        builder.ToTable("APPROVAL_STEP");
        builder.HasKey(entity => entity.Id).HasName("PK_APPROVAL_STEP");
        builder.Property<Guid>("QuoteId").HasColumnName("QUOTE_ID");
        builder.HasOne<User>().WithMany().HasForeignKey(entity => entity.AssignedTo)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_APPROVAL_STEP_ASSIGNED_USER");
        builder.HasOne<User>().WithMany().HasForeignKey(entity => entity.DecidedBy)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_APPROVAL_STEP_DECIDING_USER");
        builder.HasOne<Rule>().WithMany().HasForeignKey(entity => entity.RuleId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_APPROVAL_STEP_RULE");
        builder.Property(entity => entity.Id).HasColumnName("ID");
        builder.Property(entity => entity.Kind).HasColumnName("KIND");
        builder.Property(entity => entity.AssignedTo).HasColumnName("ASSIGNED_TO");
        builder.Property(entity => entity.RuleId).HasColumnName("RULE_ID");
        builder.Property(entity => entity.CreatedAt).HasColumnName("CREATED_AT");
        builder.Property(entity => entity.Decision).HasColumnName("DECISION");
        builder.Property(entity => entity.DecidedBy).HasColumnName("DECIDED_BY");
        builder.Property(entity => entity.DecidedAt).HasColumnName("DECIDED_AT");
        builder.Property(entity => entity.Note).HasColumnName("NOTE");
    }
}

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

public sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("AUDIT_ENTRY");
        builder.HasKey(entity => entity.Id).HasName("PK_AUDIT_ENTRY");
        builder.Property<Guid?>("QuoteId").HasColumnName("QUOTE_ID");
        builder.HasIndex(entity => new { entity.EntityType, entity.EntityKey }).HasDatabaseName("IX_AUDIT_ENTRY_ENTITY");
        builder.HasIndex(entity => entity.OccurredAt).HasDatabaseName("IX_AUDIT_ENTRY_OCCURRED_AT");
        builder.HasOne<User>().WithMany().HasForeignKey(entity => entity.ActorId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_AUDIT_ENTRY_USER");
        builder.Property(entity => entity.Id).HasColumnName("ID");
        builder.Property(entity => entity.OccurredAt).HasColumnName("OCCURRED_AT");
        builder.Property(entity => entity.ActorId).HasColumnName("ACTOR_ID");
        builder.Property(entity => entity.EntityType).HasColumnName("ENTITY_TYPE");
        builder.Property(entity => entity.EntityKey).HasColumnName("ENTITY_KEY");
        builder.Property(entity => entity.Action).HasColumnName("ACTION");
        builder.Property(entity => entity.StatusBefore).HasColumnName("STATUS_BEFORE");
        builder.Property(entity => entity.StatusAfter).HasColumnName("STATUS_AFTER");
        builder.Property(entity => entity.Field).HasColumnName("FIELD");
        builder.Property(entity => entity.ValueBefore).HasColumnName("VALUE_BEFORE");
        builder.Property(entity => entity.ValueAfter).HasColumnName("VALUE_AFTER");
        builder.Property(entity => entity.Detail).HasColumnName("DETAIL");
    }
}

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("USER");
        // BACKUP_ID has no foreign key: the ERP data has backup cycles (S01 > S02 > S03 > S01).
        builder.HasKey(entity => entity.Id).HasName("PK_USER");
        builder.Property(entity => entity.Id).HasColumnName("ID");
        builder.Property(entity => entity.Name).HasColumnName("NAME");
        builder.Property(entity => entity.Role).HasColumnName("ROLE");
        builder.Property(entity => entity.Region).HasColumnName("REGION");
        builder.Property(entity => entity.BackupId).HasColumnName("BACKUP_ID");
        builder.Property(entity => entity.OutOfOfficeFrom).HasColumnName("OUT_OF_OFFICE_FROM");
        builder.Property(entity => entity.OutOfOfficeTo).HasColumnName("OUT_OF_OFFICE_TO");
        builder.Property(entity => entity.IsActive).HasColumnName("IS_ACTIVE");
    }
}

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
