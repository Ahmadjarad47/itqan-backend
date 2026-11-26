using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.SetTaskArchived;

internal sealed class SetTaskArchivedCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time, IUserContext user, IAccessService access)
    : ICommandHandler<SetTaskArchivedCommand, TaskResponse>
{
    public ValueTask<Result<TaskResponse>> Handle(SetTaskArchivedCommand command, CancellationToken cancellationToken) =>
        TaskChange.ApplyAsync(db, unitOfWork, time, user, access, command.Id, command.ExpectedVersion, TaskActor.Manager, (task, _, _, _) =>
        {
            task.SetArchived(command.Archived);
            return ValueTask.FromResult(Result.Success());
        }, cancellationToken);
}
