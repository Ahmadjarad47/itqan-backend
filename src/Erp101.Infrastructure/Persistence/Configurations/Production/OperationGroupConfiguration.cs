using Erp101.Domain.Bom;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Production;

internal sealed class OperationGroupConfiguration : IEntityTypeConfiguration<OperationGroup>
{
    public void Configure(EntityTypeBuilder<OperationGroup> builder)
    {
        builder.ToTable("operation_groups", Schemas.Production, t => t.HasCheckConstraint("ck_operation_groups_unit_cost", "unit_cost >= 0"));
        builder.HasKey(g => g.Id);
        builder.Property(g => g.UnitCost).HasPrecision(18, 4);
        builder.HasIndex(g => g.NodeId);

        // The handlers that remove a component or an operation take its groups with them; the cascade keeps the database honest.
        builder.HasOne<BomNode>().WithMany().HasForeignKey(g => g.NodeId).OnDelete(DeleteBehavior.Cascade);
    }
}
