using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Inventory;

internal sealed class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("reservations", Schemas.Inventory, t =>
            t.HasCheckConstraint("ck_reservations_quantities", "required >= 0 AND reserved >= 0 AND consumed >= 0 AND released >= 0"));
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Required).HasPrecision(18, 4);
        builder.Property(r => r.Reserved).HasPrecision(18, 4);
        builder.Property(r => r.Consumed).HasPrecision(18, 4);
        builder.Property(r => r.Released).HasPrecision(18, 4);
        builder.Ignore(r => r.Hold);
        builder.Ignore(r => r.Missing);
        builder.HasIndex(r => new { r.OrderId, r.MaterialId }).IsUnique(); // C18: one row per card
        builder.HasIndex(r => r.MaterialId);
        builder.HasOne<Material>().WithMany().HasForeignKey(r => r.MaterialId).OnDelete(DeleteBehavior.Restrict);
    }
}
