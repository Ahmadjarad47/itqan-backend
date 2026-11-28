using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Application.Features.Tasks.Tasks.Queries.GetTasks;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetTasksFull;

public sealed record TasksFullResponse(TaskCounts Counts, PagedList<TaskResponse> Page);
