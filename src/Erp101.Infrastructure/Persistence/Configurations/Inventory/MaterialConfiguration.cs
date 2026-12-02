using Erp101.Infrastructure.Persistence.Configurations.CustomFields;
using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Inventory;

internal sealed class MaterialConfiguration : IEntityTypeConfiguration<Material>
{
    public void Configure(EntityTypeBuilder<Material> builder)
    {
        builder.ToTable("materials", Schemas.Inventory, t =>
        {
            t.HasCheckConstraint("ck_materials_limits", "min_stock >= 0 AND max_stock >= 0 AND (max_stock = 0 OR max_stock >= min_stock)"); // M3
            t.HasCheckConstraint("ck_materials_margin", "margin_value >= 0");
            t.HasCheckConstraint("ck_materials_reserved", "reserved >= 0"); // spec 13, C19
            t.HasCheckConstraint("ck_materials_unit_cost", "unit_cost >= 0");
            t.HasCheckConstraint("ck_materials_kind", $"kind IN ({Texts<MaterialKind>()})");
            t.HasCheckConstraint("ck_materials_unit", $"unit IN ({Texts<UnitOfMeasure>()})");
            t.HasCheckConstraint("ck_materials_cost_method", $"cost_method IN ({Texts<CostMethod>()})");
            t.HasCheckConstraint("ck_materials_margin_type", $"margin_type IN ({Texts<MarginType>()})");
        });

        builder.HasKey(m => m.Id);
        builder.HasCustomFields();
        // Natural order in the database ("M-9" before "M-10"), so the card list is sorted and paged there (see NaturalCollation).
        builder.Property(m => m.Code).HasMaxLength(Material.CodeMaxLength).UseCollation(NaturalCollation.Name);
        builder.Property(m => m.Name).HasMaxLength(Material.NameMaxLength);
        builder.Property(m => m.Notes).HasMaxLength(Material.NotesMaxLength);
        builder.Property(m => m.Kind).HasConversion<KebabCaseEnumConverter<MaterialKind>>().HasMaxLength(20);
        builder.Property(m => m.Unit).HasConversion<KebabCaseEnumConverter<UnitOfMeasure>>().HasMaxLength(10);
        builder.Property(m => m.CostMethod).HasConversion<KebabCaseEnumConverter<CostMethod>>().HasMaxLength(10);
        builder.Property(m => m.MarginType).HasConversion<KebabCaseEnumConverter<MarginType>>().HasMaxLength(10);
        builder.Property(m => m.MinStock).HasPrecision(18, 4);
        builder.Property(m => m.MaxStock).HasPrecision(18, 4);
        builder.Property(m => m.MarginValue).HasPrecision(18, 4);
        builder.Property(m => m.UnitCost).HasPrecision(18, 4);
        builder.Property(m => m.Reserved).HasPrecision(18, 4);
        builder.Ignore(m => m.Available);
        builder.Ignore(m => m.Stock);
        builder.Ignore(m => m.SellingPrice);
        builder.Ignore(m => m.Level);
        builder.HasIndex(m => m.Code).IsUnique(); // M1

        // W6: deleting a list option checks its cards first; Restrict keeps the database honest.
        builder.HasOne<CatalogOption>().WithMany().HasForeignKey(m => m.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CatalogOption>().WithMany().HasForeignKey(m => m.NatureId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(m => m.Locations).WithOne().HasForeignKey(l => l.MaterialId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(m => m.Locations).HasField("_locations").UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    private static string Texts<TEnum>()
        where TEnum : struct, Enum =>
        string.Join(", ", KebabCaseEnumConverter<TEnum>.AllTexts.Select(s => $"'{s}'"));
}
