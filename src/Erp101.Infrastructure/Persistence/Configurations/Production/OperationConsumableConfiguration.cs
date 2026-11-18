using Erp101.Domain.Inventory;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Production;

internal sealed class OperationConsumableConfiguration : IEntityTypeConfiguration<OperationConsumable>
{
    public void Configure(EntityTypeBuilder<OperationConsumable> builder)
    {
        builder.ToTable("operation_consumables", Schemas.Production, t => t.HasCheckConstraint("ck_operation_consumables_quantity", "quantity > 0"));
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Quantity).HasPrecision(18, 4);
        builder.HasIndex(c => new { c.OperationId, c.MaterialId }).IsUnique(); // P2
        builder.HasOne<Material>().WithMany().HasForeignKey(c => c.MaterialId).OnDelete(DeleteBehavior.Restrict); // P7
    }
}
