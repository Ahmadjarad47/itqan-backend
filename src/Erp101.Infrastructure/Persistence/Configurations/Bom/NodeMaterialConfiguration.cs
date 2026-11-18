using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Bom;

internal sealed class NodeMaterialConfiguration : IEntityTypeConfiguration<NodeMaterial>
{
    public void Configure(EntityTypeBuilder<NodeMaterial> builder)
    {
        builder.ToTable("node_materials", Schemas.Bom, t => t.HasCheckConstraint("ck_node_materials_quantity", "quantity > 0"));
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Quantity).HasPrecision(18, 4);
        builder.HasIndex(m => new { m.NodeId, m.MaterialId }).IsUnique(); // P6
        builder.HasOne<Material>().WithMany().HasForeignKey(m => m.MaterialId).OnDelete(DeleteBehavior.Restrict); // P7
    }
}
