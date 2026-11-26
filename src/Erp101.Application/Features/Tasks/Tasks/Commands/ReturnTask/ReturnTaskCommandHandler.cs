using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.ReturnTask;

internal sealed class ReturnTaskCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time, IUserContext user, IAccessService access)
    : ICommandHandler<ReturnTaskCommand, TaskResponse>
{
    public ValueTask<Result<TaskResponse>> Handle(ReturnTaskCommand command, CancellationToken cancellationToken) =>
        TaskChange.ApplyAsync(
            db, unitOfWork, time, user, access, command.Id, command.ExpectedVersion, TaskActor.Assignee,
            (task, caller, _, now) => ValueTask.FromResult(task.Return(command.Reason, command.Note ?? string.Empty, caller.Id, now)), cancellationToken);
}
