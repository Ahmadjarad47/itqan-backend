using Erp101.Domain.Bom;
using Erp101.Domain.Organization;
using Erp101.Domain.People;
using Erp101.Domain.Procurement;
using Erp101.Domain.Production;
using Erp101.Domain.Tasks;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Tasks;

internal sealed class WorkTaskConfiguration : IEntityTypeConfiguration<WorkTask>
{
    public void Configure(EntityTypeBuilder<WorkTask> builder)
    {
        builder.ToTable("tasks", Schemas.Tasks, t =>
        {
            t.HasCheckConstraint("ck_tasks_dates", "end_date >= start_date"); // T3
            t.HasCheckConstraint("ck_tasks_target", "target_quantity > 0");
            t.HasCheckConstraint("ck_tasks_kind", $"kind IN ({Texts<WorkTaskKind>()})");
            t.HasCheckConstraint("ck_tasks_status", $"status IN ({Texts<WorkTaskStatus>()})");
            t.HasCheckConstraint("ck_tasks_reject_reason", $"reject_reason IS NULL OR reject_reason IN ({Texts<TaskRejectReason>()})");
            t.HasCheckConstraint("ck_tasks_purchase_stage", $"purchase_stage IS NULL OR purchase_stage IN ({Texts<PurchaseStageKey>()})");
            t.HasCheckConstraint(
                "ck_tasks_links",
                "(kind = 'operation' AND node_id IS NOT NULL AND operation_id IS NOT NULL AND purchase_id IS NULL AND purchase_stage IS NULL) "
                + "OR (kind = 'purchase' AND node_id IS NOT NULL AND purchase_id IS NOT NULL AND purchase_stage IS NOT NULL AND operation_id IS NULL) "
                + "OR (kind = 'custom' AND operation_id IS NULL AND purchase_id IS NULL AND purchase_stage IS NULL AND title <> '')"); // T3
        });

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Number).HasMaxLength(WorkTask.NumberMaxLength);
        builder.Property(t => t.Title).HasMaxLength(WorkTask.TitleMaxLength);
        builder.Property(t => t.Description).HasMaxLength(WorkTask.TextMaxLength);
        builder.Property(t => t.Notes).HasMaxLength(WorkTask.NotesMaxLength);
        builder.Property(t => t.RejectNote).HasMaxLength(WorkTask.NotesMaxLength);
        builder.Property(t => t.TargetQuantity).HasPrecision(18, 4);
        builder.Property(t => t.Kind).HasConversion<KebabCaseEnumConverter<WorkTaskKind>>().HasMaxLength(10);
        builder.Property(t => t.Status).HasConversion<KebabCaseEnumConverter<WorkTaskStatus>>().HasMaxLength(10);
        builder.Property(t => t.RejectReason).HasConversion<KebabCaseEnumConverter<TaskRejectReason>>().HasMaxLength(10);
        builder.Property(t => t.PurchaseStage).HasConversion<KebabCaseEnumConverter<PurchaseStageKey>>().HasMaxLength(20);
        builder.Ignore(t => t.CompletedQuantity);
        builder.Ignore(t => t.ProgressPercent);

        builder.HasIndex(t => t.Number).IsUnique(); // T1
        builder.HasIndex(t => new { t.AssigneeId, t.Status });
        builder.HasIndex(t => t.ProjectId);
        builder.HasIndex(t => t.NodeId);
        builder.HasIndex(t => t.OperationId);
        builder.HasIndex(t => t.PurchaseId);
        builder.HasIndex(t => t.DepartmentId);

        // T11: the handlers delete tasks with their component, project, operation or request (for audit_log); the cascade keeps the database honest.
        builder.HasOne<Project>().WithMany().HasForeignKey(t => t.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<BomNode>().WithMany().HasForeignKey(t => t.NodeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<RoutingOperation>().WithMany().HasForeignKey(t => t.OperationId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<PurchaseRequest>().WithMany().HasForeignKey(t => t.PurchaseId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Department>().WithMany().HasForeignKey(t => t.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Employee>().WithMany().HasForeignKey(t => t.AssigneeId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_tasks_employees_assignee_id");
        builder.HasOne<Employee>().WithMany().HasForeignKey(t => t.CreatedById).OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_tasks_employees_created_by_id");

        builder.HasMany(t => t.Progress).WithOne().HasForeignKey(p => p.TaskId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(t => t.Progress).HasField("_progress").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(t => t.History).WithOne().HasForeignKey(e => e.TaskId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(t => t.History).HasField("_history").UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    private static string Texts<TEnum>()
        where TEnum : struct, Enum => string.Join(", ", KebabCaseEnumConverter<TEnum>.AllTexts.Select(s => $"'{s}'"));
}
