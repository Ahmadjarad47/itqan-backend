using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Folders.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Files;

namespace Erp101.Application.Features.Files.Folders.Commands.RenameFolder;

internal sealed class RenameFolderCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, IUserContext user, IAccessService access)
    : ICommandHandler<RenameFolderCommand, FolderResponse>
{
    public async ValueTask<Result<FolderResponse>> Handle(RenameFolderCommand command, CancellationToken cancellationToken)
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

        var name = FolderRules.CleanName(command.Name); // D1
        if (name.IsFailure)
        {
            return name.Error;
        }

        var saved = await unitOfWork.InTransactionAsync(async token =>
        {
            await locks.LockAsync("files:owner", folder.OwnerId, token);
            var tree = await FolderTree.LoadAsync(db, folder.OwnerType, folder.OwnerId, token);
            if (tree.NameTaken(folder.ParentId, name.Value, except: folder.Id))
            {
                return Result.Failure(FolderErrors.NameTaken);
            }

            var renamed = tree.Folders.Single(f => f.Id == folder.Id); // the tracked instance, loaded again inside the transaction
            var result = renamed.Rename(name.Value);
            if (result.IsFailure)
            {
                return result;
            }

            await unitOfWork.SaveChangesAsync(token);
            folder = renamed;
            return Result.Success();
        }, cancellationToken);

        return saved.IsFailure ? saved.Error : folder.ToResponse();
    }
}
