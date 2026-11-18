using Erp101.Domain.Inventory;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Inventory;

internal sealed class CatalogOptionConfiguration : IEntityTypeConfiguration<CatalogOption>
{
    public void Configure(EntityTypeBuilder<CatalogOption> builder)
    {
        var lists = string.Join(", ", KebabCaseEnumConverter<CatalogList>.AllTexts.Select(s => $"'{s}'"));
        builder.ToTable("catalog_options", Schemas.Inventory, t => t.HasCheckConstraint("ck_catalog_options_list", $"list IN ({lists})"));
        builder.HasKey(o => o.Id);
        builder.Property(o => o.List).HasConversion<KebabCaseEnumConverter<CatalogList>>().HasMaxLength(20);
        builder.Property(o => o.Name).HasMaxLength(CatalogOption.NameMaxLength);
        builder.Property(o => o.Code).HasMaxLength(CatalogOption.CodeMaxLength);
        builder.HasIndex(o => new { o.List, o.Code }).IsUnique();
    }
}
