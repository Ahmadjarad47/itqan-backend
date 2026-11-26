using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Tasks.Tasks.Common;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetTasks;

public sealed record TasksResponse(TaskCounts Counts, PagedList<TaskListItem> Page);
