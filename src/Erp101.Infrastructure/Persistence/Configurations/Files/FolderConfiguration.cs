using Erp101.Domain.Files;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Files;

internal sealed class FolderConfiguration : IEntityTypeConfiguration<Folder>
{
    public void Configure(EntityTypeBuilder<Folder> builder)
    {
        builder.ToTable("folders", Schemas.Files, t => t.HasCheckConstraint("ck_folders_owner_type", "owner_type = 'bom-node'"));

        builder.HasKey(f => f.Id);
        builder.Property(f => f.OwnerType).HasConversion<KebabCaseEnumConverter<AttachmentOwnerType>>().HasMaxLength(20);
        builder.Property(f => f.Name).HasMaxLength(FolderRules.NameMaxLength);

        // D1: sibling names are unique ignoring case. EF cannot index an expression, so the lower-cased name is a stored generated column.
        builder.Property<string>("NameKey").HasMaxLength(FolderRules.NameMaxLength).HasComputedColumnSql("lower(name)", stored: true);

        builder.HasOne<Folder>().WithMany().HasForeignKey(f => f.ParentId).OnDelete(DeleteBehavior.Restrict);

        // A null parent counts as one value (NULLS NOT DISTINCT); the soft-delete filter is added to every unique index.
        builder.HasIndex("OwnerId", nameof(Folder.ParentId), "NameKey").IsUnique().AreNullsDistinct(false).HasDatabaseName("ux_folders_siblings");
        builder.HasIndex(f => new { f.OwnerType, f.OwnerId });
        builder.HasIndex(f => f.ParentId);
    }
}
