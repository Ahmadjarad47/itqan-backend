using Erp101.Domain.People;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Production;

internal sealed class WorkstationConfiguration : IEntityTypeConfiguration<Workstation>
{
    public void Configure(EntityTypeBuilder<Workstation> builder)
    {
        builder.ToTable("workstations", Schemas.Production, t => t.HasCheckConstraint("ck_workstations_hourly_rate", "hourly_rate >= 0"));
        builder.HasKey(w => w.Id);
        builder.Property(w => w.Code).HasMaxLength(Workstation.CodeMaxLength);
        builder.Property(w => w.Name).HasMaxLength(Workstation.NameMaxLength);
        builder.Property(w => w.HourlyRate).HasPrecision(18, 4);
        builder.HasIndex(w => w.Code).IsUnique(); // R13

        // Deleting a department checks its workstations first (Department.HasProduction); Restrict keeps the database honest.
        builder.HasOne<Department>().WithMany().HasForeignKey(w => w.DepartmentId).OnDelete(DeleteBehavior.Restrict);
    }
}
