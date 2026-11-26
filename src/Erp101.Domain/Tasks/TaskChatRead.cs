namespace Erp101.Domain.Tasks;

/// <summary>When one person last opened a task's chat; unread = the others' messages after this (T9).</summary>
public sealed class TaskChatRead
{
    private TaskChatRead() { }

    public TaskChatRead(Guid taskId, Guid employeeId, DateTimeOffset readAt)
    {
        TaskId = taskId;
        EmployeeId = employeeId;
        ReadAt = readAt;
    }

    public Guid TaskId { get; private set; }

    public Guid EmployeeId { get; private set; }

    public DateTimeOffset ReadAt { get; private set; }

    public void MarkReadAt(DateTimeOffset at)
    {
        if (at > ReadAt)
        {
            ReadAt = at;
        }
    }
}
