using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Inventory;

internal sealed class StockLocationConfiguration : IEntityTypeConfiguration<StockLocation>
{
    public void Configure(EntityTypeBuilder<StockLocation> builder)
    {
        builder.ToTable("stock_locations", Schemas.Inventory, t => t.HasCheckConstraint("ck_stock_locations_quantity", "quantity >= 0")); // S2
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Quantity).HasPrecision(18, 4);

        // One row per card and place; "no shelf" counts as one place too (NULLS NOT DISTINCT, PostgreSQL 15+).
        builder.HasIndex(l => new { l.MaterialId, l.WarehouseId, l.ShelfId }).IsUnique().AreNullsDistinct(false);
        builder.HasIndex(l => l.WarehouseId);

        builder.HasOne<Warehouse>().WithMany().HasForeignKey(l => l.WarehouseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Shelf>().WithMany().HasForeignKey(l => l.ShelfId).OnDelete(DeleteBehavior.Restrict);
    }
}
