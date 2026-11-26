using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Tasks.Commands.CreateTask;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.CreateTask;

internal sealed class CreateTaskEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("tasks", async (CreateTaskRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
            {
                var command = new CreateTaskCommand(
                    r.Kind, r.ProjectId, r.NodeId, r.OperationId, r.PurchaseStage, r.Title ?? string.Empty, r.Description ?? string.Empty, r.DepartmentId,
                    r.AssigneeId, r.StartDate, r.EndDate, r.Notes ?? string.Empty, r.TargetQuantity);
                return (await sender.Send(command, ct)).ToCreatedETagResult(response, t => t.Version, t => $"/api/v1/tasks/{t.Id}");
            })
            .RequireAuthorization(Permissions.TasksManage)
            .WithTags(TasksTags.Tasks)
            .WithSummary("Send a task")
            .WithDescription("Number TSK-<year>-NNN comes from the server. The assignee must belong to the department. "
                + "kind operation: operationId of an uncompleted operation (component and project follow; targetQuantity defaults to the lot size). "
                + "kind purchase: nodeId of a component with a purchase request, and purchaseStage not yet done (target 1). "
                + "kind custom: a title, optionally nodeId or projectId. The task starts as sent.");
}
