using Erp101.Domain.Inventory;
using Erp101.Domain.Organization;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Inventory;

internal sealed class ProductionOrderConfiguration : IEntityTypeConfiguration<ProductionOrder>
{
    public void Configure(EntityTypeBuilder<ProductionOrder> builder)
    {
        var statuses = string.Join(", ", KebabCaseEnumConverter<ProductionOrderStatus>.AllTexts.Select(s => $"'{s}'"));
        builder.ToTable("production_orders", Schemas.Inventory, t =>
        {
            t.HasCheckConstraint("ck_production_orders_quantity", $"quantity BETWEEN 1 AND {ProductionOrder.MaxQuantity}");
            t.HasCheckConstraint("ck_production_orders_status", $"status IN ({statuses})");
        });

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Number).HasMaxLength(ProductionOrder.NumberMaxLength);
        builder.Property(o => o.ContractRef).HasMaxLength(ProductionOrder.ContractRefMaxLength);
        builder.Property(o => o.Status).HasConversion<KebabCaseEnumConverter<ProductionOrderStatus>>().HasMaxLength(20);
        builder.Ignore(o => o.IsActive);
        builder.HasIndex(o => o.Number).IsUnique();
        builder.HasIndex(o => new { o.ProjectId, o.Status });

        // The order is a record of a signed contract: its project and model cannot be removed from under it (spec 13, C27).
        builder.HasOne<Project>().WithMany().HasForeignKey(o => o.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ProjectModel>().WithMany().HasForeignKey(o => o.ModelId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(o => o.Reservations).WithOne().HasForeignKey(r => r.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(o => o.Reservations).HasField("_reservations").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
