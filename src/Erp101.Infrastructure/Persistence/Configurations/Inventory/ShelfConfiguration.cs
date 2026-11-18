using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Inventory;

internal sealed class ShelfConfiguration : IEntityTypeConfiguration<Shelf>
{
    public void Configure(EntityTypeBuilder<Shelf> builder)
    {
        builder.ToTable("shelves", Schemas.Inventory);
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Code).HasMaxLength(Shelf.CodeMaxLength);
        builder.Property(s => s.Name).HasMaxLength(Shelf.NameMaxLength);
        builder.HasIndex(s => new { s.WarehouseId, s.Code }).IsUnique(); // W1
    }
}
