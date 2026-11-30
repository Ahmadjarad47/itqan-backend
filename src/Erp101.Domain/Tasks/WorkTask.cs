using Erp101.Domain.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Domain.Tasks;

/// <summary>
/// A task a manager sends to an employee (spec 07). Aggregate root of its progress entries and status history: every change goes
/// through here and bumps <see cref="Revision"/>, so the task's version (ETag) covers them. The chat is not part of it (T9).
/// Rule numbers refer to docs/modules/07-tasks.md §4.
/// </summary>
public sealed class WorkTask : AuditableEntity
{
    public const int NumberMaxLength = 30;
    public const int TitleMaxLength = 200;
    public const int TextMaxLength = 2000;
    public const int NotesMaxLength = 1000;
    public const int MaxProgressEntries = 500;

    private readonly List<TaskProgressEntry> _progress = [];
    private readonly List<TaskEvent> _history = [];

    private WorkTask() { }

    private WorkTask(Guid id) : base(id) { }

    public string Number { get; private set; } = string.Empty;

    public WorkTaskKind Kind { get; private set; }

    /// <summary>Null for a standalone custom task. Deleting the component or project deletes the task (T11).</summary>
    public Guid? ProjectId { get; private set; }

    public Guid? NodeId { get; private set; }

    public Guid? OperationId { get; private set; }

    public Guid? PurchaseId { get; private set; }

    public PurchaseStageKey? PurchaseStage { get; private set; }

    /// <summary>Title of a custom task (the other kinds derive theirs).</summary>
    public string Title { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    /// <summary>The manager who created and follows the task.</summary>
    public Guid? CreatedById { get; private set; }

    public Guid DepartmentId { get; private set; }

    public Guid AssigneeId { get; private set; }

    public DateOnly StartDate { get; private set; }

    public DateOnly EndDate { get; private set; }

    public string Notes { get; private set; } = string.Empty;

    public WorkTaskStatus Status { get; private set; }

    public bool Archived { get; private set; }

    public bool SeenByAssignee { get; private set; }

    public TaskRejectReason? RejectReason { get; private set; }

    public string RejectNote { get; private set; } = string.Empty;

    public decimal TargetQuantity { get; private set; }

    public int Revision { get; private set; }

    public IReadOnlyCollection<TaskProgressEntry> Progress => _progress.AsReadOnly();

    public IReadOnlyCollection<TaskEvent> History => _history.AsReadOnly();

    public decimal CompletedQuantity => _progress.Sum(p => p.CompletedQuantity);

    /// <summary>100 when completed; else completed quantity over the target, up to 100.</summary>
    public decimal ProgressPercent => ProgressOf(Status, CompletedQuantity, TargetQuantity);

    /// <summary>The percentage above, from the three values it depends on.</summary>
    public static decimal ProgressOf(WorkTaskStatus status, decimal completedQuantity, decimal targetQuantity) =>
        status == WorkTaskStatus.Completed
            ? 100
            : targetQuantity <= 0 ? 0 : Math.Min(100, completedQuantity / targetQuantity * 100);

    public bool IsOverdueOn(DateOnly today) => Status != WorkTaskStatus.Completed && EndDate < today;

    /// <summary>T3 (the shape; that the references exist is the handler's). <paramref name="id"/> is only given by the seed.</summary>
    public static Result<WorkTask> Create(string number, TaskPlan plan, Guid? createdById, DateTimeOffset at, Guid? id = null)
    {
        var links = Validate(plan);
        if (links.IsFailure)
        {
            return links.Error;
        }

        var task = id is { } fixedId ? new WorkTask(fixedId) : new WorkTask();
        task.Number = number.Trim();
        task.CreatedById = createdById;
        task.Kind = plan.Kind;
        task.ProjectId = plan.ProjectId;
        task.NodeId = plan.NodeId;
        task.OperationId = plan.OperationId;
        task.PurchaseId = plan.PurchaseId;
        task.PurchaseStage = plan.PurchaseStage;
        task.Title = plan.Kind == WorkTaskKind.Custom ? plan.Title.Trim() : string.Empty;
        task.Description = plan.Description.Trim();
        task.DepartmentId = plan.DepartmentId;
        task.AssigneeId = plan.AssigneeId;
        task.StartDate = plan.Start;
        task.EndDate = plan.End;
        task.Notes = plan.Notes.Trim();
        task.TargetQuantity = plan.TargetQuantity;
        task.Status = WorkTaskStatus.Sent;
        task._history.Add(new TaskEvent(task.Id, WorkTaskStatus.Sent, at, createdById, string.Empty));
        return task;
    }

    /// <summary>T2: sent → accepted.</summary>
    public Result Accept(Guid by, DateTimeOffset at)
    {
        var moved = Move(WorkTaskStatus.Accepted, by, at, string.Empty);
        if (moved.IsSuccess)
        {
            SeenByAssignee = true;
        }

        return moved;
    }

    /// <summary>T2, T4: sent → rejected with a reason; the note is required for <see cref="TaskRejectReason.Other"/>.</summary>
    public Result Return(TaskRejectReason reason, string note, Guid by, DateTimeOffset at)
    {
        if (reason == TaskRejectReason.Other && string.IsNullOrWhiteSpace(note))
        {
            return TaskErrors.ReturnNoteRequired;
        }

        var moved = Move(WorkTaskStatus.Rejected, by, at, note);
        if (moved.IsSuccess)
        {
            RejectReason = reason;
            RejectNote = note.Trim();
            SeenByAssignee = true;
        }

        return moved;
    }

    /// <summary>T2: accepted → active.</summary>
    public Result Start(Guid by, DateTimeOffset at) => Move(WorkTaskStatus.Active, by, at, string.Empty);

    /// <summary>T2: active → completed. Final (no reopen).</summary>
    public Result Complete(Guid by, DateTimeOffset at) => Move(WorkTaskStatus.Completed, by, at, string.Empty);

    /// <summary>T6: only while active.</summary>
    public Result LogProgress(decimal completedQuantity, bool qualityOk, string note, DateTimeOffset at)
    {
        if (Status != WorkTaskStatus.Active)
        {
            return TaskErrors.NotActive;
        }

        if (_progress.Count >= MaxProgressEntries)
        {
            return TaskErrors.TooMuchProgress;
        }

        _progress.Add(new TaskProgressEntry(Id, at, completedQuantity, qualityOk, note));
        Revision++;
        return Result.Success();
    }

    /// <summary>T5: a returned task goes out again, to the same or another person.</summary>
    public Result Resend(Guid departmentId, Guid assigneeId, string note, Guid by, DateTimeOffset at)
    {
        var moved = Move(WorkTaskStatus.Sent, by, at, string.IsNullOrWhiteSpace(note) ? "إعادة إسناد" : note);
        if (moved.IsSuccess)
        {
            DepartmentId = departmentId;
            AssigneeId = assigneeId;
            RejectReason = null;
            RejectNote = string.Empty;
            SeenByAssignee = false;
        }

        return moved;
    }

    public void SetArchived(bool archived)
    {
        Archived = archived;
        Revision++;
    }

    /// <summary>The assignee opened it (clears the "new task" notice).</summary>
    public void MarkSeen()
    {
        if (!SeenByAssignee)
        {
            SeenByAssignee = true;
            Revision++;
        }
    }

    /// <summary>T10.</summary>
    public Result EnsureDeletable() => Status == WorkTaskStatus.Sent && !SeenByAssignee ? Result.Success() : TaskErrors.Started;

    private Result Move(WorkTaskStatus to, Guid by, DateTimeOffset at, string note)
    {
        if (!CanMove(Status, to))
        {
            return TaskErrors.InvalidStatus;
        }

        Status = to;
        _history.Add(new TaskEvent(Id, to, at, by, note));
        Revision++;
        return Result.Success();
    }

    private static bool CanMove(WorkTaskStatus from, WorkTaskStatus to) => (from, to) switch
    {
        (WorkTaskStatus.Sent, WorkTaskStatus.Accepted) => true,
        (WorkTaskStatus.Sent, WorkTaskStatus.Rejected) => true,
        (WorkTaskStatus.Accepted, WorkTaskStatus.Active) => true,
        (WorkTaskStatus.Active, WorkTaskStatus.Completed) => true,
        (WorkTaskStatus.Rejected, WorkTaskStatus.Sent) => true,
        _ => false,
    };

    private static Result Validate(TaskPlan plan)
    {
        if (plan.End < plan.Start)
        {
            return TaskErrors.InvalidDates;
        }

        if (plan.TargetQuantity <= 0)
        {
            return TaskErrors.InvalidLinks;
        }

        return plan.Kind switch
        {
            WorkTaskKind.Operation when plan.NodeId is null || plan.OperationId is null || plan.PurchaseId is not null || plan.PurchaseStage is not null
                => TaskErrors.InvalidLinks,
            WorkTaskKind.Purchase when plan.NodeId is null || plan.PurchaseId is null || plan.PurchaseStage is null || plan.OperationId is not null
                => TaskErrors.InvalidLinks,
            WorkTaskKind.Custom when plan.OperationId is not null || plan.PurchaseId is not null || plan.PurchaseStage is not null
                => TaskErrors.InvalidLinks,
            WorkTaskKind.Custom when string.IsNullOrWhiteSpace(plan.Title) => TaskErrors.TitleRequired,
            _ => Result.Success(),
        };
    }
}
