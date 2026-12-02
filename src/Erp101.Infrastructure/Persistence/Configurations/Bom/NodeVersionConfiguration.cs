using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Bom;

internal sealed class NodeVersionConfiguration : IEntityTypeConfiguration<NodeVersion>
{
    public void Configure(EntityTypeBuilder<NodeVersion> builder)
    {
        builder.ToTable("node_versions", Schemas.Bom, t => t.HasCheckConstraint("ck_node_versions_number", "number > 0"));
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Description).HasMaxLength(NodeVersion.DescriptionMaxLength);
        builder.HasIndex(v => new { v.NodeId, v.Number }).IsUnique(); // C1
        builder.HasOne<BomNode>().WithMany().HasForeignKey(v => v.NodeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Material>().WithMany().HasForeignKey(v => v.MaterialId).OnDelete(DeleteBehavior.SetNull);
    }
}
