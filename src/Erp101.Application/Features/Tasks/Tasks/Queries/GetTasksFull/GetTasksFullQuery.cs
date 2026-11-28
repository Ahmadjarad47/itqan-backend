using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Queries.GetTasks;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetTasksFull;

/// <summary>
/// <c>GET tasks?view=full</c>: the same filters, counts, order and paging as the manager's list; each item is what <c>GET tasks/{id}</c>
/// returns (progress entries, history, the caller's unread count and version).
/// </summary>
public sealed record GetTasksFullQuery(GetTasksQuery Filter) : IQuery<TasksFullResponse>;
