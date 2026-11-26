using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Chat.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Tasks.Chat.Commands.MarkTaskChatRead;

internal sealed class MarkTaskChatReadCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time, IUserContext user, IAccessService access)
    : ICommandHandler<MarkTaskChatReadCommand>
{
    public async ValueTask<Result> Handle(MarkTaskChatReadCommand command, CancellationToken cancellationToken)
    {
        var caller = await TaskChatAccess.CallerAsync(db, user, access, command.TaskId, cancellationToken);
        if (caller.IsFailure)
        {
            return caller.Error;
        }

        await TaskChatReads.MarkAsync(db, command.TaskId, caller.Value.Id, time.GetUtcNow(), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
