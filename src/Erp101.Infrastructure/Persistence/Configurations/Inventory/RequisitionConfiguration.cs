using Erp101.Domain.Inventory;
using Erp101.Domain.Organization;
using Erp101.Domain.People;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Inventory;

internal sealed class RequisitionConfiguration : IEntityTypeConfiguration<Requisition>
{
    public void Configure(EntityTypeBuilder<Requisition> builder)
    {
        var origins = string.Join(", ", KebabCaseEnumConverter<RequisitionOrigin>.AllTexts.Select(s => $"'{s}'"));
        var statuses = string.Join(", ", KebabCaseEnumConverter<RequisitionStatus>.AllTexts.Select(s => $"'{s}'"));
        builder.ToTable("requisitions", Schemas.Inventory, t =>
        {
            t.HasCheckConstraint("ck_requisitions_dates", "due_date >= request_date"); // Q2
            t.HasCheckConstraint("ck_requisitions_requester", "department_id IS NOT NULL OR requester <> ''"); // Q2
            t.HasCheckConstraint("ck_requisitions_origin", $"origin IN ({origins})");
            t.HasCheckConstraint("ck_requisitions_status", $"status IN ({statuses})");
        });

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Number).HasMaxLength(Requisition.NumberMaxLength);
        builder.Property(r => r.Requester).HasMaxLength(Requisition.RequesterMaxLength);
        builder.Property(r => r.Notes).HasMaxLength(Requisition.NotesMaxLength);
        builder.Property(r => r.Origin).HasConversion<KebabCaseEnumConverter<RequisitionOrigin>>().HasMaxLength(10);
        builder.Property(r => r.Status).HasConversion<KebabCaseEnumConverter<RequisitionStatus>>().HasMaxLength(20);
        builder.Ignore(r => r.IsOpen);
        builder.HasIndex(r => r.Number).IsUnique(); // Q1
        builder.HasIndex(r => r.Status);

        // The requesting department, project and warehouse may go later; the requisition stays as a record.
        builder.HasOne<Department>().WithMany().HasForeignKey(r => r.DepartmentId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Project>().WithMany().HasForeignKey(r => r.ProjectId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Warehouse>().WithMany().HasForeignKey(r => r.WarehouseId).OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(r => r.Lines).WithOne().HasForeignKey(l => l.RequisitionId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
