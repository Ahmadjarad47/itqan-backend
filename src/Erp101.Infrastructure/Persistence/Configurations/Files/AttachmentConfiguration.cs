using Erp101.Domain.Files;
using Erp101.Domain.Procurement;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Files;

internal sealed class AttachmentConfiguration : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.ToTable("attachments", Schemas.Files, t =>
        {
            t.HasCheckConstraint("ck_attachments_size", "size > 0");
            t.HasCheckConstraint("ck_attachments_owner_type", $"owner_type IN ({Texts<AttachmentOwnerType>()})");
            t.HasCheckConstraint("ck_attachments_kind", $"kind IN ({Texts<AttachmentKind>()})");
            t.HasCheckConstraint("ck_attachments_sub_key", $"sub_key IS NULL OR sub_key IN ({Texts<PurchaseStageKey>()})");
            t.HasCheckConstraint("ck_attachments_stage_only_for_purchase", "(owner_type = 'purchase') = (sub_key IS NOT NULL)"); // A3
            t.HasCheckConstraint("ck_attachments_sub_id_needs_stage", "sub_id IS NULL OR sub_key IS NOT NULL"); // spec 11, T24
            t.HasCheckConstraint("ck_attachments_image_only_on_nodes", "kind <> 'image' OR owner_type = 'bom-node'"); // spec 10, I3
            t.HasCheckConstraint("ck_attachments_preview_status", $"preview_status IN ({Texts<PreviewStatus>()})");
            t.HasCheckConstraint("ck_attachments_folder_only_on_nodes", "folder_id IS NULL OR owner_type = 'bom-node'"); // spec 18, D2
        });

        builder.HasKey(a => a.Id);
        builder.Property(a => a.PreviewStatus).HasConversion<KebabCaseEnumConverter<PreviewStatus>>().HasMaxLength(10).HasDefaultValue(PreviewStatus.None);
        builder.Property(a => a.PreviewKey).HasMaxLength(220);
        builder.HasOne<Folder>().WithMany().HasForeignKey(a => a.FolderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(a => new { a.OwnerId, a.FolderId });
        builder.Property(a => a.OwnerType).HasConversion<KebabCaseEnumConverter<AttachmentOwnerType>>().HasMaxLength(20);
        builder.Property(a => a.Kind).HasConversion<KebabCaseEnumConverter<AttachmentKind>>().HasMaxLength(20);
        builder.Property(a => a.SubKey).HasConversion<KebabCaseEnumConverter<PurchaseStageKey>>().HasMaxLength(20);
        builder.Property(a => a.FileName).HasMaxLength(AttachmentRules.NameMaxLength);
        builder.Property(a => a.ContentType).HasMaxLength(Attachment.ContentTypeMaxLength);
        builder.Property(a => a.StorageKey).HasMaxLength(200);

        builder.HasIndex(a => new { a.OwnerType, a.OwnerId, a.SubKey, a.SubId });
        builder.HasIndex(a => a.StorageKey).IsUnique();
    }

    private static string Texts<TEnum>()
        where TEnum : struct, Enum => string.Join(", ", KebabCaseEnumConverter<TEnum>.AllTexts.Select(s => $"'{s}'"));
}
