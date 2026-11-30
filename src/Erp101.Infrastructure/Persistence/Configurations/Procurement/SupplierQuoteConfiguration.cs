using Erp101.Domain.Procurement;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Procurement;

internal sealed class SupplierQuoteConfiguration : IEntityTypeConfiguration<SupplierQuote>
{
    public void Configure(EntityTypeBuilder<SupplierQuote> builder)
    {
        var channels = string.Join(", ", KebabCaseEnumConverter<ContactChannel>.AllTexts.Select(s => $"'{s}'"));
        builder.ToTable("supplier_quotes", Schemas.Procurement, t =>
        {
            t.HasCheckConstraint("ck_supplier_quotes_amounts", "unit_price >= 0 AND shipping_cost >= 0 AND lead_time_days >= 0");
            t.HasCheckConstraint("ck_supplier_quotes_offered_quantity", "offered_quantity > 0");
            t.HasCheckConstraint("ck_supplier_quotes_channel", $"channel IN ({channels})");
        });

        builder.HasKey(q => q.Id);
        builder.Property(q => q.UnitPrice).HasPrecision(18, 4);
        builder.Property(q => q.OfferedQuantity).HasPrecision(18, 4);
        builder.Ignore(q => q.Total);
        builder.Property(q => q.ShippingCost).HasPrecision(18, 4);
        builder.Property(q => q.PaymentTerms).HasMaxLength(SupplierQuote.TermsMaxLength);
        builder.Property(q => q.Warranty).HasMaxLength(SupplierQuote.TermsMaxLength);
        builder.Property(q => q.Note).HasMaxLength(SupplierQuote.NoteMaxLength);
        builder.Property(q => q.Channel).HasConversion<KebabCaseEnumConverter<ContactChannel>>().HasMaxLength(10);
        builder.HasIndex(q => q.RequestId);
        builder.HasIndex(q => q.SupplierId);
        builder.HasOne<Supplier>().WithMany().HasForeignKey(q => q.SupplierId).OnDelete(DeleteBehavior.Restrict); // R13
    }
}
