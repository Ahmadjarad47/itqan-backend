using Erp101.Domain.Production;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Production;

internal sealed class OperationInputConfiguration : IEntityTypeConfiguration<OperationInput>
{
    public void Configure(EntityTypeBuilder<OperationInput> builder)
    {
        var kinds = string.Join(", ", KebabCaseEnumConverter<OperationInputKind>.AllTexts.Select(s => $"'{s}'"));
        builder.ToTable("operation_inputs", Schemas.Production, t =>
        {
            t.HasCheckConstraint("ck_operation_inputs_quantity", "quantity > 0"); // R10
            t.HasCheckConstraint("ck_operation_inputs_kind", $"kind IN ({kinds})");
        });

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Kind).HasConversion<KebabCaseEnumConverter<OperationInputKind>>().HasMaxLength(20);
        builder.Property(i => i.Quantity).HasPrecision(18, 4);
        builder.HasIndex(i => i.OperationId);

        // A component or an operation depending on kind, so no foreign key (ERD: polymorphic reference).
        builder.HasIndex(i => i.RefId);
    }
}
