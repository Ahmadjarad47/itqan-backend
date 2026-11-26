using Erp101.Domain.People;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Tasks;

internal sealed class TaskMessageConfiguration : IEntityTypeConfiguration<TaskMessage>
{
    public void Configure(EntityTypeBuilder<TaskMessage> builder)
    {
        builder.ToTable("task_messages", Schemas.Tasks, t => t.HasCheckConstraint("ck_task_messages_text", "length(text) BETWEEN 1 AND 2000")); // T9
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Text).HasMaxLength(TaskMessage.TextMaxLength);
        builder.HasIndex(m => new { m.TaskId, m.At });

        // Chat is outside the task's aggregate (T9): a plain foreign key, no navigation from the task.
        builder.HasOne<WorkTask>().WithMany().HasForeignKey(m => m.TaskId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Employee>().WithMany().HasForeignKey(m => m.AuthorId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_task_messages_employees_author_id");
    }
}
