using Erp101.Domain.Procurement;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Procurement;

internal sealed class PurchaseAwardConfiguration : IEntityTypeConfiguration<PurchaseAward>
{
    public void Configure(EntityTypeBuilder<PurchaseAward> builder)
    {
        var results = string.Join(", ", KebabCaseEnumConverter<QualityResult>.AllTexts.Select(s => $"'{s}'"));
        builder.ToTable("purchase_awards", Schemas.Procurement, t =>
        {
            t.HasCheckConstraint("ck_purchase_awards_quantity", "quantity > 0");
            t.HasCheckConstraint("ck_purchase_awards_quality_result", $"quality_result IS NULL OR quality_result IN ({results})");
        });

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Quantity).HasPrecision(18, 4);
        builder.Property(a => a.PoNumber).HasMaxLength(PurchaseRequest.NumberMaxLength);
        builder.Property(a => a.PoNote).HasMaxLength(PurchaseAward.NoteMaxLength);
        builder.Property(a => a.ArrivalNote).HasMaxLength(PurchaseAward.NoteMaxLength);
        builder.Property(a => a.QualityNote).HasMaxLength(PurchaseAward.NoteMaxLength);
        builder.Property(a => a.CorrectiveAction).HasMaxLength(PurchaseRequest.CorrectiveActionMaxLength);
        builder.Property(a => a.QualityResult).HasConversion<KebabCaseEnumConverter<QualityResult>>().HasMaxLength(10);
        builder.Ignore(a => a.DueDate);

        builder.HasIndex(a => a.RequestId);
        builder.HasIndex(a => a.QuoteId).IsUnique();
        builder.HasIndex(a => a.PoNumber).IsUnique(); // T15
        builder.HasIndex(a => a.SupplierId);
        builder.HasOne<SupplierQuote>().WithMany().HasForeignKey(a => a.QuoteId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Supplier>().WithMany().HasForeignKey(a => a.SupplierId).OnDelete(DeleteBehavior.Restrict); // R13
    }
}
