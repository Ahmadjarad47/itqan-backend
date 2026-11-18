using Erp101.Domain.Inventory;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Inventory;

internal sealed class WarehouseConfiguration : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> builder)
    {
        builder.ToTable("warehouses", Schemas.Inventory);
        builder.HasKey(w => w.Id);
        builder.Property(w => w.Code).HasMaxLength(Warehouse.CodeMaxLength);
        builder.Property(w => w.Name).HasMaxLength(Warehouse.NameMaxLength);
        builder.Property(w => w.Address).HasMaxLength(Warehouse.AddressMaxLength);
        builder.Property(w => w.Phones).HasMaxLength(Warehouse.PhonesMaxLength);
        builder.HasIndex(w => w.Code).IsUnique(); // W1

        // W3: the delete handler moves sub-warehouses up first; Restrict keeps the database honest.
        builder.HasOne<Warehouse>().WithMany().HasForeignKey(w => w.ParentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Employee>().WithMany().HasForeignKey(w => w.ManagerId).OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_warehouses_employees_manager_id");

        builder.HasMany(w => w.Shelves).WithOne().HasForeignKey(s => s.WarehouseId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(w => w.Shelves).HasField("_shelves").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
