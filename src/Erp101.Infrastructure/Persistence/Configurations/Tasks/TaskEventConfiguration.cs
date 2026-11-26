using Erp101.Domain.People;
using Erp101.Domain.Tasks;
using Erp101.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Tasks;

internal sealed class TaskEventConfiguration : IEntityTypeConfiguration<TaskEvent>
{
    public void Configure(EntityTypeBuilder<TaskEvent> builder)
    {
        var statuses = string.Join(", ", KebabCaseEnumConverter<WorkTaskStatus>.AllTexts.Select(s => $"'{s}'"));
        builder.ToTable("task_events", Schemas.Tasks, t => t.HasCheckConstraint("ck_task_events_status", $"status IN ({statuses})"));
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Status).HasConversion<KebabCaseEnumConverter<WorkTaskStatus>>().HasMaxLength(10);
        builder.Property(e => e.Note).HasMaxLength(TaskEvent.NoteMaxLength);
        builder.HasIndex(e => e.TaskId);
        builder.HasOne<Employee>().WithMany().HasForeignKey(e => e.ById).OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_task_events_employees_by_id");
    }
}
