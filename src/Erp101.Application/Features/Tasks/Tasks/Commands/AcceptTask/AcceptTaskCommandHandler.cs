using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.AcceptTask;

internal sealed class AcceptTaskCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time, IUserContext user, IAccessService access)
    : ICommandHandler<AcceptTaskCommand, TaskResponse>
{
    public ValueTask<Result<TaskResponse>> Handle(AcceptTaskCommand command, CancellationToken cancellationToken) =>
        TaskChange.ApplyAsync(
            db, unitOfWork, time, user, access, command.Id, command.ExpectedVersion, TaskActor.Assignee,
            (task, caller, _, now) => ValueTask.FromResult(task.Accept(caller.Id, now)), cancellationToken);
}
