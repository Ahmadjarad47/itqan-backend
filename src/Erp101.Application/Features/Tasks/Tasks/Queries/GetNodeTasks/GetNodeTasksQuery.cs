using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Tasks.Tasks.Common;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetNodeTasks;

/// <summary>The tasks on a component and below it that are not archived, newest first.</summary>
public sealed record GetNodeTasksQuery(Guid NodeId, PageRequest Page) : IQuery<PagedList<TaskListItem>>;
