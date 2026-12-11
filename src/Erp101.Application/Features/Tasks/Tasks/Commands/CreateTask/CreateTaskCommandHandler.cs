using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.CreateTask;

internal sealed class CreateTaskCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, INumberSequence sequence, TimeProvider time, IUserContext user, IAccessService access)
    : ICommandHandler<CreateTaskCommand, TaskResponse>
{
    public async ValueTask<Result<TaskResponse>> Handle(CreateTaskCommand command, CancellationToken cancellationToken)
    {
        var caller = await TaskCaller.ResolveAsync(user, access, cancellationToken);
        if (caller.IsFailure)
        {
            return caller.Error;
        }

        var assignee = await TaskChecks.AssigneeInDepartmentAsync(db, command.DepartmentId, command.AssigneeId, cancellationToken);
        if (assignee.IsFailure)
        {
            return assignee.Error;
        }

        var links = await ResolveLinksAsync(command, cancellationToken);
        if (links.IsFailure)
        {
            return links.Error;
        }

        var now = time.GetUtcNow();
        var number = await TaskChecks.NextNumberAsync(db, sequence, now.UtcDateTime.Year, cancellationToken);
        var (projectId, nodeId, operationId, purchaseId, stage, target) = links.Value;
        var plan = new TaskPlan(
            command.Kind, projectId, nodeId, operationId, purchaseId, stage, command.Title, command.Description, command.DepartmentId, command.AssigneeId,
            command.StartDate, command.EndDate, command.Notes, target);
        var created = WorkTask.Create(number, plan, caller.Value.Id, now);
        if (created.IsFailure)
        {
            return created.Error;
        }

        db.Tasks.Add(created.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await TaskView.BuildAsync(db, created.Value, caller.Value.Id, DateOnly.FromDateTime(now.UtcDateTime), cancellationToken);
    }

    /// <summary>T3: what the kind points at exists and may be given a task; the project and component follow from it.</summary>
    private async Task<Result<TaskLinks>> ResolveLinksAsync(
        CreateTaskCommand command, CancellationToken cancellationToken)
    {
        switch (command.Kind)
        {
            case WorkTaskKind.Operation:
            {
                if (command.OperationId is not { } operationId)
                {
                    return TaskErrors.InvalidLinks;
                }

                var operation = await db.Operations.AsNoTracking().SingleOrDefaultAsync(o => o.Id == operationId, cancellationToken);
                if (operation is null || (command.NodeId is { } given && given != operation.NodeId))
                {
                    return TaskErrors.OperationNotFound;
                }

                if (operation.Completed)
                {
                    return TaskErrors.OperationCompleted;
                }

                var route = await RouteLoader.ForNodeAsync(db, operation.NodeId, forChange: false, cancellationToken);
                return new TaskLinks(route!.Node.ProjectId, operation.NodeId, operationId, null, null, command.TargetQuantity ?? route.LotSize);
            }

            case WorkTaskKind.Purchase:
            {
                if (command.NodeId is not { } nodeId || command.PurchaseStage is not { } stage)
                {
                    return TaskErrors.InvalidLinks;
                }

                var node = await db.BomNodes.AsNoTracking().Where(n => n.Id == nodeId).Select(n => new { n.ProjectId }).SingleOrDefaultAsync(cancellationToken);
                if (node is null)
                {
                    return TaskErrors.NodeNotFound;
                }

                var request = await db.PurchaseRequests.AsNoTracking().Include(p => p.Stages).SingleOrDefaultAsync(p => p.NodeId == nodeId, cancellationToken);
                if (request is null)
                {
                    return TaskErrors.PurchaseNotFound;
                }

                return request.Stage(stage).Done
                    ? TaskErrors.PurchaseStageDone
                    : new TaskLinks(node.ProjectId, nodeId, null, request.Id, stage, command.TargetQuantity ?? 1);
            }

            default:
            {
                Guid? projectId = command.ProjectId;
                if (command.NodeId is { } nodeId)
                {
                    var node = await db.BomNodes.AsNoTracking().Where(n => n.Id == nodeId).Select(n => new { n.ProjectId }).SingleOrDefaultAsync(cancellationToken);
                    if (node is null)
                    {
                        return TaskErrors.NodeNotFound;
                    }

                    projectId = node.ProjectId;
                }
                else if (projectId is { } id && !await db.Projects.AnyAsync(p => p.Id == id, cancellationToken))
                {
                    return TaskErrors.ProjectNotFound;
                }

                return new TaskLinks(projectId, command.NodeId, null, null, null, command.TargetQuantity ?? 1);
            }
        }
    }

    private sealed record TaskLinks(Guid? ProjectId, Guid? NodeId, Guid? OperationId, Guid? PurchaseId, PurchaseStageKey? Stage, decimal Target);
}
