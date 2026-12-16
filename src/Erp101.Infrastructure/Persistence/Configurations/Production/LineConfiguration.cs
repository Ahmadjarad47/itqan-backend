using Erp101.Domain.Production;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Production;

internal sealed class LineConfiguration : IEntityTypeConfiguration<Line>
{
    public void Configure(EntityTypeBuilder<Line> builder)
    {
        builder.ToTable("lines", Schemas.Production, t =>
            t.HasCheckConstraint("ck_lines_kind", $"kind IN ({string.Join(", ", KebabCaseEnumConverter<LineKind>.AllTexts.Select(s => $"'{s}'"))})"));
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Code).HasMaxLength(Line.CodeMaxLength);
        builder.Property(l => l.Name).HasMaxLength(Line.NameMaxLength);
        builder.Property(l => l.Kind).HasConversion<KebabCaseEnumConverter<LineKind>>().HasMaxLength(20).HasDefaultValue(LineKind.Internal);
        builder.HasIndex(l => l.Code).IsUnique(); // L1
    }
}
