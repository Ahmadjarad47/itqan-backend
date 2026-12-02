using Erp101.Infrastructure.Persistence.Configurations.CustomFields;
using Erp101.Domain.Bom;
using Erp101.Domain.People;
using Erp101.Domain.Production;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Production;

internal sealed class RoutingOperationConfiguration : IEntityTypeConfiguration<RoutingOperation>
{
    public void Configure(EntityTypeBuilder<RoutingOperation> builder)
    {
        builder.ToTable("operations", Schemas.Production, t =>
        {
            t.HasCheckConstraint("ck_operations_sequence", "sequence >= 1"); // R2
            t.HasCheckConstraint("ck_operations_window", "earliest_start <= latest_finish"); // R3
            t.HasCheckConstraint(
                "ck_operations_non_negative",
                "company_hourly_rate >= 0 AND lump_unit_cost >= 0 AND machine_hourly_rate >= 0 AND worker_hourly_rate >= 0 AND external_unit_cost >= 0 AND planned_hours >= 0 AND actual_hours >= 0 "
                + "AND setup_minutes >= 0 AND run_minutes_per_unit >= 0 AND completed_quantity >= 0"); // R4
            t.HasCheckConstraint("ck_operations_progress", "progress_percent BETWEEN 0 AND 100"); // R4
            t.HasCheckConstraint("ck_operations_location", $"location IN ({Texts<OperationLocation>()})");
            t.HasCheckConstraint("ck_operations_cost_mode", $"cost_mode IN ({Texts<OperationCostMode>()})");
            t.HasCheckConstraint("ck_operations_progress_mode", $"progress_mode IN ({Texts<ProgressMode>()})");
            t.HasCheckConstraint("ck_operations_qc_status", $"qc_status IN ({Texts<QcStatus>()})");
        });

        builder.HasKey(o => o.Id);
        builder.HasCustomFields();
        builder.Property(o => o.Name).HasMaxLength(RoutingOperation.NameMaxLength);
        builder.Property(o => o.Description).HasMaxLength(RoutingOperation.TextMaxLength);
        builder.Property(o => o.Instructions).HasMaxLength(RoutingOperation.TextMaxLength);
        builder.Property(o => o.DelayReason).HasMaxLength(RoutingOperation.TextMaxLength);
        builder.Property(o => o.QcNote).HasMaxLength(RoutingOperation.TextMaxLength);
        builder.Property(o => o.Subcontractor).HasMaxLength(RoutingOperation.SubcontractorMaxLength);
        builder.Property(o => o.Location).HasConversion<KebabCaseEnumConverter<OperationLocation>>().HasMaxLength(20);
        builder.Property(o => o.ProgressMode).HasConversion<KebabCaseEnumConverter<ProgressMode>>().HasMaxLength(20);
        builder.Property(o => o.QcStatus).HasConversion<KebabCaseEnumConverter<QcStatus>>().HasMaxLength(20);
        builder.Property(o => o.CostMode).HasConversion<KebabCaseEnumConverter<OperationCostMode>>().HasMaxLength(20);

        foreach (var number in new[]
                 {
                     nameof(RoutingOperation.CompanyHourlyRate), nameof(RoutingOperation.LumpUnitCost), nameof(RoutingOperation.MachineHourlyRate),
                     nameof(RoutingOperation.WorkerHourlyRate), nameof(RoutingOperation.ExternalUnitCost), nameof(RoutingOperation.PlannedHours),
                     nameof(RoutingOperation.ActualHours), nameof(RoutingOperation.SetupMinutes), nameof(RoutingOperation.RunMinutesPerUnit),
                     nameof(RoutingOperation.ProgressPercent), nameof(RoutingOperation.CompletedQuantity),
                 })
        {
            builder.Property(number).HasPrecision(18, 4);
        }

        builder.HasIndex(o => new { o.NodeId, o.Sequence }).IsUnique(); // R2
        builder.HasIndex(o => o.WorkstationId);
        builder.HasIndex(o => o.GroupId);
        builder.HasIndex(o => new { o.EarliestStart, o.LatestFinish }); // the Gantt window

        // R12: the BOM and project handlers remove operations themselves (for audit_log); the cascade keeps the database honest.
        builder.HasOne<BomNode>().WithMany().HasForeignKey(o => o.NodeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Workstation>().WithMany().HasForeignKey(o => o.WorkstationId).OnDelete(DeleteBehavior.Restrict); // R13
        builder.HasOne<Department>().WithMany().HasForeignKey(o => o.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OperationGroup>().WithMany().HasForeignKey(o => o.GroupId).OnDelete(DeleteBehavior.SetNull); // L13

        builder.HasMany(o => o.Inputs).WithOne().HasForeignKey(i => i.OperationId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(o => o.Inputs).HasField("_inputs").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(o => o.Consumables).WithOne().HasForeignKey(c => c.OperationId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(o => o.Consumables).HasField("_consumables").UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    private static string Texts<TEnum>()
        where TEnum : struct, Enum =>
        string.Join(", ", KebabCaseEnumConverter<TEnum>.AllTexts.Select(s => $"'{s}'"));
}
