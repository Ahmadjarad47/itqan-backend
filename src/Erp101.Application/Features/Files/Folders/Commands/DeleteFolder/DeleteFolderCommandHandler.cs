using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Folders.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Folders.Commands.DeleteFolder;

internal sealed class DeleteFolderCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, IUserContext user, IAccessService access)
    : ICommandHandler<DeleteFolderCommand>
{
    public async ValueTask<Result> Handle(DeleteFolderCommand command, CancellationToken cancellationToken)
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

        return await unitOfWork.InTransactionAsync(async token =>
        {
            // Uploads and moves into the folder take the same lock, so no file slips in while it is being emptied.
            await locks.LockAsync("files:owner", folder.OwnerId, token);
            var tree = await FolderTree.LoadAsync(db, folder.OwnerType, folder.OwnerId, token);
            var ids = FolderRules.SubtreeOf(folder.Id, tree.Parents);
            var files = await db.Attachments.Where(a => a.FolderId != null && ids.Contains(a.FolderId.Value)).ToListAsync(token);
            db.Attachments.RemoveRange(files); // the files first, then the folders
            db.Folders.RemoveRange(tree.Folders.Where(f => ids.Contains(f.Id)));
            await unitOfWork.SaveChangesAsync(token);
            return Result.Success();
        }, cancellationToken);
    }
}
