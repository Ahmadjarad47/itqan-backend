using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Tasks.Queries.GetDepartmentReport;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.GetDepartmentReport;

internal sealed class GetDepartmentReportEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("tasks/report/departments", async (ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetDepartmentReportQuery(), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.TasksManage)
            .WithTags(TasksTags.Tasks)
            .WithSummary("Tasks per department (manager)")
            .WithDescription("Every task of each department, archived included: total, active, completed, completedQuantity, qualityIssues, average progress.");
}
