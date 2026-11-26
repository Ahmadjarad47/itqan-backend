using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Tasks;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetTasks;

/// <summary>
/// The manager's list, newest first. <paramref name="Archived"/> chooses the archive or the active list; <paramref name="OverdueOnly"/> keeps
/// tasks past their end date and not completed. The counts follow the assignee, department, project, component and kind filters only.
/// </summary>
public sealed record GetTasksQuery(
    WorkTaskStatus? Status,
    bool Archived,
    WorkTaskKind? Kind,
    Guid? AssigneeId,
    Guid? DepartmentId,
    Guid? ProjectId,
    Guid? NodeId,
    bool OverdueOnly,
    PageRequest Page) : IQuery<TasksResponse>;
