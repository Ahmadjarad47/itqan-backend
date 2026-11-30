using Erp101.Domain.Procurement;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Procurement;

internal sealed class SupplierContactConfiguration : IEntityTypeConfiguration<SupplierContact>
{
    public void Configure(EntityTypeBuilder<SupplierContact> builder)
    {
        var channels = string.Join(", ", KebabCaseEnumConverter<ContactChannel>.AllTexts.Select(s => $"'{s}'"));
        builder.ToTable("supplier_contacts", Schemas.Procurement, t => t.HasCheckConstraint("ck_supplier_contacts_channel", $"channel IN ({channels})"));
        builder.HasKey(c => c.Id);
        builder.Property(c => c.RfqNumber).HasMaxLength(PurchaseRequest.NumberMaxLength);
        builder.HasIndex(c => c.RfqNumber).IsUnique(); // T5
        builder.Property(c => c.Channel).HasConversion<KebabCaseEnumConverter<ContactChannel>>().HasMaxLength(10);
        builder.Property(c => c.Note).HasMaxLength(SupplierContact.NoteMaxLength);
        builder.HasIndex(c => c.RequestId);
        builder.HasIndex(c => c.SupplierId);
        builder.HasOne<Supplier>().WithMany().HasForeignKey(c => c.SupplierId).OnDelete(DeleteBehavior.Restrict); // R13
    }
}
