using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Tasks.Tasks.Queries.GetTasks;
using Erp101.Domain.People;
using Erp101.Domain.Tasks;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.GetTasks;

internal sealed class GetTasksEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("tasks", async (
                    ISender sender,
                    CancellationToken ct,
                    string? status = null,
                    bool archived = false,
                    string? kind = null,
                    Guid? assigneeId = null,
                    Guid? departmentId = null,
                    Guid? projectId = null,
                    Guid? nodeId = null,
                    bool overdue = false,
                    int page = 1,
                    int pageSize = 50) =>
            {
                var parsedStatus = KebabCaseEnum.ParseQuery<WorkTaskStatus>(status, nameof(status), out var statusProblem);
                if (statusProblem is not null)
                {
                    return statusProblem;
                }

                var parsedKind = KebabCaseEnum.ParseQuery<WorkTaskKind>(kind, nameof(kind), out var kindProblem);
                if (kindProblem is not null)
                {
                    return kindProblem;
                }

                var query = new GetTasksQuery(
                    parsedStatus, archived, parsedKind, assigneeId, departmentId, projectId, nodeId, overdue, new PageRequest(page, pageSize));
                return (await sender.Send(query, ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.TasksManage)
            .WithTags(TasksTags.Tasks)
            .WithSummary("All tasks (manager)")
            .WithDescription("Newest first, paged. archived=true lists the archive. status: sent | accepted | rejected | active | completed. kind: operation | purchase | custom. "
                + "overdue=true keeps the tasks past their end date and not completed. counts give the active tasks per status, the overdue ones and the archive's size "
                + "(following the assignee, department, project, component and kind filters). Each item has the caller's unread chat count.");
}
