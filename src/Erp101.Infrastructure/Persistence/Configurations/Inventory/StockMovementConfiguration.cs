using Erp101.Domain.Inventory;
using Erp101.Domain.Procurement;
using Erp101.Domain.Production;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Inventory;

internal sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        var types = string.Join(", ", KebabCaseEnumConverter<StockMovementType>.AllTexts.Select(s => $"'{s}'"));
        var sources = string.Join(", ", KebabCaseEnumConverter<ReceiptSource>.AllTexts.Select(s => $"'{s}'"));
        builder.ToTable("stock_movements", Schemas.Inventory, t =>
        {
            t.HasCheckConstraint("ck_stock_movements_quantity", "quantity <> 0");
            t.HasCheckConstraint("ck_stock_movements_type", $"type IN ({types})");
            t.HasCheckConstraint("ck_stock_movements_source", $"source IS NULL OR source IN ({sources})");
        });

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Type).HasConversion<KebabCaseEnumConverter<StockMovementType>>().HasMaxLength(20);
        builder.Property(m => m.Source).HasConversion<KebabCaseEnumConverter<ReceiptSource>>().HasMaxLength(20);
        builder.Property(m => m.Quantity).HasPrecision(18, 4);
        builder.Property(m => m.UnitCost).HasPrecision(18, 4);
        builder.Property(m => m.SellPrice).HasPrecision(18, 4);
        builder.Property(m => m.DocumentNo).HasMaxLength(StockMovement.DocumentMaxLength);
        builder.Property(m => m.Reference).HasMaxLength(StockMovement.ReferenceMaxLength);
        builder.Ignore(m => m.IsOutgoing);

        builder.HasIndex(m => new { m.MaterialId, m.Date, m.At }); // the card's ledger, in order
        // The whole ledger, newest first: a page is read from the index instead of sorting every movement.
        builder.HasIndex(m => new { m.Date, m.At }).IsDescending().HasFilter("is_deleted = false");
        builder.HasIndex(m => m.DocumentNo); // the movements of the documents a page shows
        builder.HasIndex(m => m.WarehouseId);
        builder.HasIndex(m => m.TransferId);
        builder.HasIndex(m => m.RequisitionId);
        builder.HasIndex(m => m.OperationId);
        builder.HasIndex(m => m.PurchaseId);
        builder.HasIndex(m => m.SupplierId);

        // S7: movements are never deleted, so what they point at stays (M5, W3, W4 check this first).
        builder.HasOne<Material>().WithMany().HasForeignKey(m => m.MaterialId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Warehouse>().WithMany().HasForeignKey(m => m.WarehouseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Shelf>().WithMany().HasForeignKey(m => m.ShelfId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Requisition>().WithMany().HasForeignKey(m => m.RequisitionId).OnDelete(DeleteBehavior.Restrict);

        // Part 06: a received purchase keeps its history; its supplier and request cannot be deleted from under it (R11, R13).
        builder.HasOne<PurchaseRequest>().WithMany().HasForeignKey(m => m.PurchaseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Supplier>().WithMany().HasForeignKey(m => m.SupplierId).OnDelete(DeleteBehavior.Restrict);

        // A deleted operation (with its component) keeps its consumption history; the link is cleared.
        builder.HasOne<RoutingOperation>().WithMany().HasForeignKey(m => m.OperationId).OnDelete(DeleteBehavior.SetNull);
    }
}
