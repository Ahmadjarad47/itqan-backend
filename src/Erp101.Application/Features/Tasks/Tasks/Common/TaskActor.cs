namespace Erp101.Application.Features.Tasks.Tasks.Common;

/// <summary>Who may make a change: only the task's assignee (spec 07 §3), or whoever the endpoint's permission already let in.</summary>
internal enum TaskActor
{
    Assignee = 0,
    Manager = 1,
}
