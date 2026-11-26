using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.LogTaskProgress;

internal sealed class LogTaskProgressCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time, IUserContext user, IAccessService access)
    : ICommandHandler<LogTaskProgressCommand, TaskResponse>
{
    public ValueTask<Result<TaskResponse>> Handle(LogTaskProgressCommand command, CancellationToken cancellationToken) =>
        TaskChange.ApplyAsync(db, unitOfWork, time, user, access, command.Id, command.ExpectedVersion, TaskActor.Assignee, async (task, _, _, now) =>
        {
            var logged = task.LogProgress(command.CompletedQuantity, command.QualityOk, command.Note ?? string.Empty, now);
            if (logged.IsFailure || task.Kind != WorkTaskKind.Operation || task.OperationId is not { } operationId)
            {
                return logged;
            }

            // T6: the task's percent raises the operation's progress, never lowers it.
            var operation = await db.Operations.SingleOrDefaultAsync(o => o.Id == operationId, cancellationToken);
            operation?.RaiseProgress(task.ProgressPercent);
            return logged;
        }, cancellationToken);
}
