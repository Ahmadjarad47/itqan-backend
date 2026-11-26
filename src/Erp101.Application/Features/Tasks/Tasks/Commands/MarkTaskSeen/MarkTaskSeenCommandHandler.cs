using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Tasks;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.MarkTaskSeen;

internal sealed class MarkTaskSeenCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IUserContext user, IAccessService access)
    : ICommandHandler<MarkTaskSeenCommand>
{
    public async ValueTask<Result> Handle(MarkTaskSeenCommand command, CancellationToken cancellationToken)
    {
        var caller = await TaskCaller.ResolveAsync(user, access, cancellationToken);
        if (caller.IsFailure)
        {
            return caller.Error;
        }

        var task = await TaskLoader.LoadAsync(db, command.Id, forChange: true, cancellationToken);
        if (task is null)
        {
            return TaskErrors.NotFound;
        }

        if (task.AssigneeId != caller.Value.Id)
        {
            return TaskErrors.NotAssignee;
        }

        task.MarkSeen();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
