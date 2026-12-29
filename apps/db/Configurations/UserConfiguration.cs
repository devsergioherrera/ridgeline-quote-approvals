using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Ridgeline.Domain.Users;

namespace Ridgeline.Persistence.Configurations;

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
