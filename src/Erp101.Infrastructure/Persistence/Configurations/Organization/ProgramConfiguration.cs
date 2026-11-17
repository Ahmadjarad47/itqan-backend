using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Organization;

internal sealed class ProgramConfiguration : IEntityTypeConfiguration<Program>
{
    public void Configure(EntityTypeBuilder<Program> builder)
    {
        builder.ToTable("programs", Schemas.Organization);
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Code).HasMaxLength(Program.CodeMaxLength);
        builder.Property(p => p.Name).HasMaxLength(Program.NameMaxLength);
        builder.Property(p => p.Description).HasMaxLength(Program.DescriptionMaxLength);
        builder.HasIndex(p => p.Code).IsUnique(); // P1
    }
}
