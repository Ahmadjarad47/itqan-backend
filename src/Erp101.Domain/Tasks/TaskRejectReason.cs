namespace Erp101.Domain.Tasks;

/// <summary>Why the assignee returned a task: no time, wrong department, or another reason (the note is then required).</summary>
public enum TaskRejectReason
{
    Time = 0,
    Department = 1,
    Other = 2,
}
