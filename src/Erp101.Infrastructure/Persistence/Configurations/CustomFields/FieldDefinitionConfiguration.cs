using Erp101.Domain.CustomFields;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.CustomFields;

internal sealed class FieldDefinitionConfiguration : IEntityTypeConfiguration<FieldDefinition>
{
    public void Configure(EntityTypeBuilder<FieldDefinition> builder)
    {
        var entities = string.Join(", ", KebabCaseEnumConverter<CustomFieldEntity>.AllTexts.Select(s => $"'{s}'"));
        var types = string.Join(", ", KebabCaseEnumConverter<CustomFieldType>.AllTexts.Select(s => $"'{s}'"));
        builder.ToTable("field_definitions", Schemas.CustomFields, t =>
        {
            t.HasCheckConstraint("ck_field_definitions_entity", $"entity IN ({entities})");
            t.HasCheckConstraint("ck_field_definitions_type", $"type IN ({types})");
            t.HasCheckConstraint("ck_field_definitions_position", "position >= 1");

            // F1: only select and multiselect have options (1 to 50), every other type has none.
            t.HasCheckConstraint(
                "ck_field_definitions_options",
                "(type IN ('select', 'multiselect') AND cardinality(options) BETWEEN 1 AND 50) OR (type NOT IN ('select', 'multiselect') AND cardinality(options) = 0)");
        });

        builder.HasKey(f => f.Id);
        builder.Property(f => f.Entity).HasConversion<KebabCaseEnumConverter<CustomFieldEntity>>().HasMaxLength(20);
        builder.Property(f => f.Type).HasConversion<KebabCaseEnumConverter<CustomFieldType>>().HasMaxLength(20);
        builder.Property(f => f.Label).HasMaxLength(FieldDefinition.LabelMaxLength);
        builder.Property(f => f.Placeholder).HasMaxLength(FieldDefinition.PlaceholderMaxLength);
        builder.Property(f => f.Unit).HasMaxLength(FieldDefinition.UnitMaxLength);

        // The options are kept in a private array and stored as text[].
        builder.Ignore(f => f.Options);
        builder.Ignore(f => f.HasChoices);
        builder.Property<string[]>("_options").HasColumnName("options").HasColumnType("text[]");

        builder.HasIndex(f => new { f.Entity, f.Label }).IsUnique(); // F1
        builder.HasIndex(f => new { f.Entity, f.Position });
    }
}
