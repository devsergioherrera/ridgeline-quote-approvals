using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Ridgeline.Domain.Auditing;
using Ridgeline.Domain.Users;

namespace Ridgeline.Persistence.Configurations;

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
