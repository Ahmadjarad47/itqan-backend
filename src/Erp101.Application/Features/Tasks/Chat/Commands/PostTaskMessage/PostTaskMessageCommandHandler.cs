using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Chat.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Chat.Commands.PostTaskMessage;

internal sealed class PostTaskMessageCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time, IUserContext user, IAccessService access)
    : ICommandHandler<PostTaskMessageCommand, TaskMessageResponse>
{
    public async ValueTask<Result<TaskMessageResponse>> Handle(PostTaskMessageCommand command, CancellationToken cancellationToken)
    {
        var caller = await TaskChatAccess.CallerAsync(db, user, access, command.TaskId, cancellationToken);
        if (caller.IsFailure)
        {
            return caller.Error;
        }

        // A soft cap: two messages sent at once may both get the last place, which does no harm.
        if (await db.TaskMessages.CountAsync(m => m.TaskId == command.TaskId, cancellationToken) >= TaskMessage.MaxPerTask)
        {
            return TaskErrors.ChatFull;
        }

        var now = time.GetUtcNow();
        var posted = TaskMessage.Post(command.TaskId, caller.Value.Id, now, command.Text);
        if (posted.IsFailure)
        {
            return posted.Error;
        }

        db.TaskMessages.Add(posted.Value);
        await TaskChatReads.MarkAsync(db, command.TaskId, caller.Value.Id, now, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var author = await db.Employees.AsNoTracking().Where(e => e.Id == caller.Value.Id).Select(e => e.Name).SingleAsync(cancellationToken);
        var message = posted.Value;
        return new TaskMessageResponse(message.Id, message.TaskId, message.AuthorId, author, message.At, message.Text);
    }
}
