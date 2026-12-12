using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Production;

internal sealed class StationOperationConfiguration : IEntityTypeConfiguration<StationOperation>
{
    public void Configure(EntityTypeBuilder<StationOperation> builder)
    {
        builder.ToTable("station_operations", Schemas.Production, t =>
        {
            t.HasCheckConstraint("ck_station_operations_setup_minutes", "setup_minutes >= 0");
            t.HasCheckConstraint("ck_station_operations_run_minutes_per_unit", "run_minutes_per_unit >= 0");
        });
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Name).HasMaxLength(StationOperation.NameMaxLength);
        builder.Property(o => o.SetupMinutes).HasPrecision(18, 4);
        builder.Property(o => o.RunMinutesPerUnit).HasPrecision(18, 4);
        builder.HasOne<Workstation>().WithMany().HasForeignKey(o => o.WorkstationId).OnDelete(DeleteBehavior.Cascade);

        // Not unique: a move swaps two rows in one save, in any statement order (spec 21, S1).
        builder.HasIndex(o => new { o.WorkstationId, o.Order });
    }
}
