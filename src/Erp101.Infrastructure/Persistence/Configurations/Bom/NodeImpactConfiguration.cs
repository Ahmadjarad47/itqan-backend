using Erp101.Domain.Bom;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Bom;

internal sealed class NodeImpactConfiguration : IEntityTypeConfiguration<NodeImpact>
{
    public void Configure(EntityTypeBuilder<NodeImpact> builder)
    {
        builder.ToTable("node_impacts", Schemas.Bom, t => t.HasCheckConstraint("ck_node_impacts_distinct", "influencer_node_id <> affected_node_id"));
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Description).HasMaxLength(NodeImpact.DescriptionMaxLength);
        builder.HasIndex(i => new { i.InfluencerNodeId, i.AffectedNodeId }).IsUnique(); // C4
        builder.HasIndex(i => i.AffectedNodeId);
        builder.HasOne<Project>().WithMany().HasForeignKey(i => i.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<BomNode>().WithMany().HasForeignKey(i => i.InfluencerNodeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<BomNode>().WithMany().HasForeignKey(i => i.AffectedNodeId).OnDelete(DeleteBehavior.Cascade);
    }
}
