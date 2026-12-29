using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;
using Ridgeline.Domain.Users;

namespace Ridgeline.Persistence.Configurations;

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
