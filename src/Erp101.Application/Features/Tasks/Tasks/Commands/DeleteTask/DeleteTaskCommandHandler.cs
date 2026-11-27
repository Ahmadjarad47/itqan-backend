using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Domain.Files;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Tasks;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.DeleteTask;

internal sealed class DeleteTaskCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : ICommandHandler<DeleteTaskCommand>
{
    public async ValueTask<Result> Handle(DeleteTaskCommand command, CancellationToken cancellationToken)
    {
        var task = await TaskLoader.LoadAsync(db, command.Id, forChange: true, cancellationToken);
        if (task is null)
        {
            return TaskErrors.NotFound;
        }

        if (!task.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var deletable = task.EnsureDeletable(); // T10
        if (deletable.IsFailure)
        {
            return deletable;
        }

        await AttachmentCleanup.RemoveForAsync(db, AttachmentOwnerType.Task, [task.Id], cancellationToken); // spec 09, A4
        db.Tasks.Remove(task);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
