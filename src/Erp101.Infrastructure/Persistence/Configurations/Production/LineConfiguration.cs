using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Production;

internal sealed class LineConfiguration : IEntityTypeConfiguration<Line>
{
    public void Configure(EntityTypeBuilder<Line> builder)
    {
        builder.ToTable("lines", Schemas.Production);
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Code).HasMaxLength(Line.CodeMaxLength);
        builder.Property(l => l.Name).HasMaxLength(Line.NameMaxLength);
        builder.HasIndex(l => l.Code).IsUnique(); // L1
    }
}
