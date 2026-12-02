using Erp101.Domain.People;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Production;

internal sealed class WorkstationConfiguration : IEntityTypeConfiguration<Workstation>
{
    public void Configure(EntityTypeBuilder<Workstation> builder)
    {
        builder.ToTable("workstations", Schemas.Production);
        builder.HasKey(w => w.Id);
        builder.Property(w => w.Code).HasMaxLength(Workstation.CodeMaxLength);
        builder.Property(w => w.Name).HasMaxLength(Workstation.NameMaxLength);
        builder.HasIndex(w => w.Code).IsUnique(); // R13

        // Deleting a department checks its workstations first (Department.HasProduction); Restrict keeps the database honest.
        builder.HasOne<Department>().WithMany().HasForeignKey(w => w.DepartmentId).OnDelete(DeleteBehavior.Restrict);

        // L1: a line with stations is not deleted (the handler says so); Restrict keeps the database honest.
        builder.HasOne<Line>().WithMany().HasForeignKey(w => w.LineId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(w => w.LineId);

        builder.HasMany(w => w.Rates).WithOne().HasForeignKey(r => r.WorkstationId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(w => w.Rates).HasField("_rates").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
