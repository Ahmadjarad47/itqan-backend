using Erp101.Infrastructure.Persistence.Configurations.CustomFields;
using System.Text.Json;
using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;
using Erp101.Domain.Organization;
using Erp101.Domain.Procurement;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Procurement;

internal sealed class PurchaseRequestConfiguration : IEntityTypeConfiguration<PurchaseRequest>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<PurchaseRequest> builder)
    {
        var priorities = string.Join(", ", KebabCaseEnumConverter<PurchasePriority>.AllTexts.Select(s => $"'{s}'"));
        var results = string.Join(", ", KebabCaseEnumConverter<QualityResult>.AllTexts.Select(s => $"'{s}'"));
        var units = string.Join(", ", KebabCaseEnumConverter<UnitOfMeasure>.AllTexts.Select(s => $"'{s}'"));
        builder.ToTable("purchase_requests", Schemas.Procurement, t =>
        {
            t.HasCheckConstraint("ck_purchase_requests_quantity", "quantity > 0");
            t.HasCheckConstraint("ck_purchase_requests_priority", $"priority IN ({priorities})");
            t.HasCheckConstraint("ck_purchase_requests_quality_result", $"quality_result IS NULL OR quality_result IN ({results})");
            t.HasCheckConstraint("ck_purchase_requests_unit", $"unit IN ({units})");
            t.HasCheckConstraint("ck_purchase_requests_unit_price", "unit_price IS NULL OR unit_price >= 0");
        });

        builder.HasKey(p => p.Id);
        builder.HasCustomFields();
        builder.Property(p => p.Number).HasMaxLength(PurchaseRequest.NumberMaxLength);
        builder.Property(p => p.Title).HasMaxLength(PurchaseRequest.TitleMaxLength);
        builder.Property(p => p.Quantity).HasPrecision(18, 4);
        builder.Property(p => p.UnitPrice).HasPrecision(18, 4);
        builder.Property(p => p.CorrectiveAction).HasMaxLength(PurchaseRequest.CorrectiveActionMaxLength);
        builder.Property(p => p.Unit).HasConversion<KebabCaseEnumConverter<UnitOfMeasure>>().HasMaxLength(10);
        builder.Property(p => p.Priority).HasConversion<KebabCaseEnumConverter<PurchasePriority>>().HasMaxLength(10);
        builder.Property(p => p.QualityResult).HasConversion<KebabCaseEnumConverter<QualityResult>>().HasMaxLength(10);

        // R8: the matrix is always read and written whole.
        builder.Property(p => p.Mcdm)
            .HasColumnType("jsonb")
            .HasConversion(
                m => JsonSerializer.Serialize(m, Json),
                text => JsonSerializer.Deserialize<McdmMatrix>(text, Json)!,
                new ValueComparer<McdmMatrix>(
                    (a, b) => JsonSerializer.Serialize(a, Json) == JsonSerializer.Serialize(b, Json),
                    m => JsonSerializer.Serialize(m, Json).GetHashCode(StringComparison.Ordinal),
                    m => JsonSerializer.Deserialize<McdmMatrix>(JsonSerializer.Serialize(m, Json), Json)!));

        builder.Ignore(p => p.Kind);
        builder.Ignore(p => p.IsStarted);
        builder.Ignore(p => p.IsReceived);
        builder.Ignore(p => p.IsCompleted);
        builder.Ignore(p => p.IsIncoming);
        builder.Ignore(p => p.IsAwaitingQuotes);
        builder.Ignore(p => p.IsAwaitingReceipt);
        builder.Ignore(p => p.CurrentStageIndex);
        builder.Ignore(p => p.Progress);
        builder.Ignore(p => p.UncoveredQuantity);
        builder.Ignore(p => p.HasReceipts);
        builder.Ignore(p => p.ReceivedUnitPrice);

        builder.HasIndex(p => p.Number).IsUnique(); // R1
        builder.HasIndex(p => p.NodeId).IsUnique(); // one request per component (NULLs are distinct)
        builder.HasIndex(p => p.ProjectId);
        builder.HasIndex(p => p.SupplierId);
        builder.HasIndex(p => p.MaterialId);

        // R12: deleting the component or project is handled by the handlers (started requests are unlinked); SetNull keeps the database honest.
        builder.HasOne<Project>().WithMany().HasForeignKey(p => p.ProjectId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<BomNode>().WithMany().HasForeignKey(p => p.NodeId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Material>().WithMany().HasForeignKey(p => p.MaterialId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Warehouse>().WithMany().HasForeignKey(p => p.WarehouseId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Supplier>().WithMany().HasForeignKey(p => p.SupplierId).OnDelete(DeleteBehavior.Restrict); // R13

        builder.HasMany(p => p.Stages).WithOne().HasForeignKey(s => s.RequestId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Stages).HasField("_stages").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(p => p.Contacts).WithOne().HasForeignKey(c => c.RequestId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Contacts).HasField("_contacts").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(p => p.Awards).WithOne().HasForeignKey(a => a.RequestId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Awards).HasField("_awards").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(p => p.EtaRevisions).WithOne().HasForeignKey(r => r.RequestId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.EtaRevisions).HasField("_etaRevisions").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(p => p.Quotes).WithOne().HasForeignKey(q => q.RequestId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Quotes).HasField("_quotes").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
