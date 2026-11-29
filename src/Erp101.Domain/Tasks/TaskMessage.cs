using Erp101.Domain.Common;

namespace Erp101.Domain.Tasks;

/// <summary>
/// A chat message inside a task. Chat lives outside the task's aggregate (T9): posting never changes the task's version,
/// so the manager and the assignee can talk while either is editing the task.
/// </summary>
public sealed class TaskMessage : Entity, IAuditExempt
{
    public const int TextMaxLength = 2000;
    public const int MaxPerTask = 5000;

    private TaskMessage() { }

    private TaskMessage(Guid taskId, Guid authorId, DateTimeOffset at, string text)
    {
        TaskId = taskId;
        AuthorId = authorId;
        At = at;
        Text = text;
    }

    public Guid TaskId { get; private set; }

    public Guid AuthorId { get; private set; }

    public DateTimeOffset At { get; private set; }

    public string Text { get; private set; } = string.Empty;

    /// <summary>Text is trimmed; empty or longer than <see cref="TextMaxLength"/> is refused.</summary>
    public static Result<TaskMessage> Post(Guid taskId, Guid authorId, DateTimeOffset at, string text)
    {
        var body = text.Trim();
        return body.Length is 0 or > TextMaxLength ? TaskErrors.MessageInvalid : new TaskMessage(taskId, authorId, at, body);
    }
}
