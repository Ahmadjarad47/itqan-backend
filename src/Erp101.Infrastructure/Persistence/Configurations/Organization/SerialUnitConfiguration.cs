using Erp101.Domain.Organization;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Organization;

internal sealed class SerialUnitConfiguration : IEntityTypeConfiguration<SerialUnit>
{
    public void Configure(EntityTypeBuilder<SerialUnit> builder)
    {
        var statuses = string.Join(", ", KebabCaseEnumConverter<SerialUnitStatus>.AllTexts.Select(s => $"'{s}'"));
        builder.ToTable("serial_units", Schemas.Organization, t =>
        {
            t.HasCheckConstraint("ck_serial_units_status", $"status IN ({statuses})");
            t.HasCheckConstraint("ck_serial_units_number", "number >= 1");
        });
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Serial).HasMaxLength(ProjectModel.CodeMaxLength + 8);
        builder.Property(u => u.Note).HasMaxLength(SerialUnit.NoteMaxLength);
        builder.Property(u => u.Status).HasConversion<KebabCaseEnumConverter<SerialUnitStatus>>().HasMaxLength(20);

        builder.HasIndex(u => u.ProductionOrderId);
        builder.HasIndex(u => u.Serial).IsUnique(); // P9
        builder.HasIndex(u => new { u.ModelId, u.Number }).IsUnique(); // P8
    }
}
