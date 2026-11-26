using Erp101.Domain.People;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.Tasks;

internal sealed class TaskChatReadConfiguration : IEntityTypeConfiguration<TaskChatRead>
{
    public void Configure(EntityTypeBuilder<TaskChatRead> builder)
    {
        builder.ToTable("task_chat_reads", Schemas.Tasks);
        builder.HasKey(r => new { r.TaskId, r.EmployeeId });
        builder.HasOne<WorkTask>().WithMany().HasForeignKey(r => r.TaskId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Employee>().WithMany().HasForeignKey(r => r.EmployeeId).OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_task_chat_reads_employees_employee_id");
    }
}
