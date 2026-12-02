using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Production;

internal sealed class WorkstationRateConfiguration : IEntityTypeConfiguration<WorkstationRate>
{
    public void Configure(EntityTypeBuilder<WorkstationRate> builder)
    {
        builder.ToTable("workstation_rates", Schemas.Production, t => t.HasCheckConstraint("ck_workstation_rates_rate", "rate >= 0"));
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Rate).HasPrecision(18, 4);
        builder.HasIndex(r => new { r.WorkstationId, r.EffectiveFrom }).IsUnique(); // L3
    }
}
