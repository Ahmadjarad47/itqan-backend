using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Tasks.Tasks.Common;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetMyCompletedTasks;

/// <summary>The caller's completed tasks that are not archived, newest first, a page at a time and each in full.</summary>
public sealed record GetMyCompletedTasksQuery(PageRequest Page) : IQuery<PagedList<TaskResponse>>;
