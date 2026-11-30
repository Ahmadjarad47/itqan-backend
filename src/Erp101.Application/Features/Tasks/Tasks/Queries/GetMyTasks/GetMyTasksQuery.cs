using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetMyTasks;

/// <summary>
/// The caller's own tasks that are not archived, newest first, each with the caller's unread chat count.
/// <paramref name="OpenOnly"/> leaves the completed ones out; they are read a page at a time.
/// </summary>
public sealed record GetMyTasksQuery(bool OpenOnly = false) : IQuery<IReadOnlyList<TaskListItem>>;
