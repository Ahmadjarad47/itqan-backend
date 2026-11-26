using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Tasks;

internal sealed class TaskProgressEntryConfiguration : IEntityTypeConfiguration<TaskProgressEntry>
{
    public void Configure(EntityTypeBuilder<TaskProgressEntry> builder)
    {
        builder.ToTable("task_progress", Schemas.Tasks, t => t.HasCheckConstraint("ck_task_progress_quantity", "completed_quantity >= 0"));
        builder.HasKey(p => p.Id);
        builder.Property(p => p.CompletedQuantity).HasPrecision(18, 4);
        builder.Property(p => p.Note).HasMaxLength(TaskProgressEntry.NoteMaxLength);
        builder.HasIndex(p => p.TaskId);
    }
}
