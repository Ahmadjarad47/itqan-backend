using Erp101.Domain.Procurement;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Procurement;

internal sealed class PurchaseStageConfiguration : IEntityTypeConfiguration<PurchaseStage>
{
    public void Configure(EntityTypeBuilder<PurchaseStage> builder)
    {
        var keys = string.Join(", ", KebabCaseEnumConverter<PurchaseStageKey>.AllTexts.Select(s => $"'{s}'"));
        builder.ToTable("purchase_stages", Schemas.Procurement, t =>
        {
            t.HasCheckConstraint("ck_purchase_stages_key", $"key IN ({keys})");
            t.HasCheckConstraint("ck_purchase_stages_position", "position BETWEEN 1 AND 10");
        });

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Key).HasConversion<KebabCaseEnumConverter<PurchaseStageKey>>().HasMaxLength(20);
        builder.Property(s => s.Note).HasMaxLength(PurchaseStage.NoteMaxLength);
        builder.HasIndex(s => new { s.RequestId, s.Key }).IsUnique();
    }
}
