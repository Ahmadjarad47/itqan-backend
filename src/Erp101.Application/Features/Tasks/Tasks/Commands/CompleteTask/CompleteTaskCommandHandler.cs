using Erp101.Domain.People;
using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Tasks;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.CompleteTask;

internal sealed class CompleteTaskCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, TimeProvider time, IUserContext user, IAccessService access)
    : ICommandHandler<CompleteTaskCommand, TaskResponse>
{
    public ValueTask<Result<TaskResponse>> Handle(CompleteTaskCommand command, CancellationToken cancellationToken) =>
        TaskChange.ApplyAsync(db, unitOfWork, time, user, access, command.Id, command.ExpectedVersion, TaskActor.Assignee, async (task, caller, _, now) =>
        {
            var completed = task.Complete(caller.Id, now);
            if (completed.IsFailure || task.Kind != WorkTaskKind.Operation || task.OperationId is not { } operationId)
            {
                return completed;
            }

            // T7: the operation is completed with it; short consumables refuse both (P4).
            var (operation, route) = await RouteLoader.ForOperationAsync(db, operationId, forChange: true, cancellationToken);
            if (operation is null || route is null)
            {
                return completed;
            }

            var showAmounts = (await access.GetAsync(caller.Id, cancellationToken))?.Has(Permissions.InventoryView) == true;
            return await OperationCompletion.SetCompletedAsync(
                db, locks, operation, route.LotSize, completed: true, actualFinish: null, now, showAmounts, cancellationToken);
        }, cancellationToken);
}
