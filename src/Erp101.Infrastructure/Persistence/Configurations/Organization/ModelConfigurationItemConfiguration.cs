using Erp101.Domain.Bom;
using Erp101.Domain.Organization;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Organization;

internal sealed class ModelConfigurationItemConfiguration : IEntityTypeConfiguration<ModelConfigurationItem>
{
    public void Configure(EntityTypeBuilder<ModelConfigurationItem> builder)
    {
        builder.ToTable("model_configuration_items", Schemas.Organization);
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.Property(i => i.NodeCode).HasMaxLength(BomNode.CodeMaxLength);
        builder.Property(i => i.NodeName).HasMaxLength(BomNode.NameMaxLength);
        builder.Property(i => i.Quantity).HasPrecision(18, 4);
        builder.Property(i => i.Unit).HasConversion<KebabCaseEnumConverter<UnitOfMeasure>>().HasMaxLength(10);
        builder.HasIndex(i => i.ModelId);
        builder.HasIndex(i => i.VersionId); // C3: which versions a configuration used
    }
}
