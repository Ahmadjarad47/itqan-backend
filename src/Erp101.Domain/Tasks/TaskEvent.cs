using Erp101.Domain.Common;

namespace Erp101.Domain.Tasks;

/// <summary>One status change in the task's history (T8). Part of its <see cref="WorkTask"/>.</summary>
public sealed class TaskEvent : Entity, IAuditExempt
{
    public const int NoteMaxLength = 500;

    private TaskEvent() { }

    internal TaskEvent(Guid taskId, WorkTaskStatus status, DateTimeOffset at, Guid? byId, string note)
    {
        TaskId = taskId;
        Status = status;
        At = at;
        ById = byId;
        Note = note.Trim();
    }

    public Guid TaskId { get; private set; }

    public WorkTaskStatus Status { get; private set; }

    public DateTimeOffset At { get; private set; }

    public Guid? ById { get; private set; }

    public string Note { get; private set; } = string.Empty;
}
