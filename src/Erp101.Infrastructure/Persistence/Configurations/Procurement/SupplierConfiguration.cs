using Erp101.Infrastructure.Persistence.Configurations.CustomFields;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Procurement;

internal sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("suppliers", Schemas.Procurement, t => t.HasCheckConstraint("ck_suppliers_rating", "rating BETWEEN 1 AND 5"));
        builder.HasKey(s => s.Id);
        builder.HasCustomFields();
        builder.Property(s => s.Name).HasMaxLength(Supplier.NameMaxLength);
        builder.Property(s => s.Category).HasMaxLength(Supplier.CategoryMaxLength);
        builder.Property(s => s.ContactPerson).HasMaxLength(Supplier.ContactPersonMaxLength);
        builder.Property(s => s.Phone).HasMaxLength(Supplier.PhoneMaxLength);
        builder.Property(s => s.Email).HasMaxLength(Supplier.EmailMaxLength);
        builder.Property(s => s.City).HasMaxLength(Supplier.CityMaxLength);
        builder.HasIndex(s => s.Name).IsUnique();
    }
}
