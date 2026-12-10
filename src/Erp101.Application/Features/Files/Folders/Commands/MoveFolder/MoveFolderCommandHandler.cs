using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Folders.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Files;

namespace Erp101.Application.Features.Files.Folders.Commands.MoveFolder;

internal sealed class MoveFolderCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, IUserContext user, IAccessService access)
    : ICommandHandler<MoveFolderCommand, FolderResponse>
{
    public async ValueTask<Result<FolderResponse>> Handle(MoveFolderCommand command, CancellationToken cancellationToken)
    {
        var loaded = await FolderAccess.LoadForEditAsync(db, user, access, command.Id, cancellationToken);
        if (loaded.IsFailure)
        {
            return loaded.Error;
        }

        var folder = loaded.Value;
        if (!folder.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var saved = await unitOfWork.InTransactionAsync(async token =>
        {
            await locks.LockAsync("files:owner", folder.OwnerId, token);
            var tree = await FolderTree.LoadAsync(db, folder.OwnerType, folder.OwnerId, token);
            var target = await FolderAccess.CheckTargetAsync(db, tree, command.ParentId, token); // D3: same component
            if (target.IsFailure)
            {
                return target;
            }

            if (FolderRules.WouldCycle(folder.Id, command.ParentId, tree.Parents)) // D3
            {
                return Result.Failure(FolderErrors.Cycle);
            }

            if (!FolderRules.FitsDepth(folder.Id, command.ParentId, tree.Parents)) // D1
            {
                return Result.Failure(FolderErrors.TooDeep);
            }

            if (tree.NameTaken(command.ParentId, folder.Name, except: folder.Id))
            {
                return Result.Failure(FolderErrors.NameTaken);
            }

            var moving = tree.Folders.Single(f => f.Id == folder.Id); // the tracker is empty inside the transaction: change the instance loaded here
            moving.MoveTo(command.ParentId);
            folder = moving;
            await unitOfWork.SaveChangesAsync(token);
            return Result.Success();
        }, cancellationToken);

        return saved.IsFailure ? saved.Error : folder.ToResponse();
    }
}
