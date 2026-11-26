using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetMyTasks;

/// <summary>The caller's own tasks that are not archived, newest first, each with the caller's unread chat count.</summary>
public sealed record GetMyTasksQuery : IQuery<IReadOnlyList<TaskListItem>>;
