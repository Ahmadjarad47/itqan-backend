using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Application.Features.Files.Folders.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Files;

namespace Erp101.Application.Features.Files.Folders.Commands.CreateFolder;

internal sealed class CreateFolderCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, IUserContext user, IAccessService access)
    : ICommandHandler<CreateFolderCommand, FolderResponse>
{
    public async ValueTask<Result<FolderResponse>> Handle(CreateFolderCommand command, CancellationToken cancellationToken)
    {
        if (command.OwnerType != AttachmentOwnerType.BomNode)
        {
            return FolderErrors.OwnerNotSupported;
        }

        var allowed = await AttachmentAccess.RequireAsync(db, user, access, command.OwnerType, command.OwnerId, edit: true, cancellationToken);
        if (allowed.IsFailure)
        {
            return allowed.Error;
        }

        if (!await AttachmentAccess.OwnerExistsAsync(db, command.OwnerType, command.OwnerId, cancellationToken))
        {
            return FileErrors.OwnerNotFound;
        }

        var created = Folder.Create(command.OwnerType, command.OwnerId, command.ParentId, command.Name); // D1
        if (created.IsFailure)
        {
            return created.Error;
        }

        var folder = created.Value;
        var saved = await unitOfWork.InTransactionAsync(async token =>
        {
            await locks.LockAsync("files:owner", command.OwnerId, token);
            var tree = await FolderTree.LoadAsync(db, command.OwnerType, command.OwnerId, token);
            var parent = await FolderAccess.CheckTargetAsync(db, tree, command.ParentId, token);
            if (parent.IsFailure)
            {
                return parent;
            }

            if (tree.Folders.Count >= FolderRules.MaxPerOwner)
            {
                return Result.Failure(FolderErrors.TooMany);
            }

            if (FolderRules.DepthOf(command.ParentId, tree.Parents) + 1 > FolderRules.MaxDepth)
            {
                return Result.Failure(FolderErrors.TooDeep);
            }

            if (tree.NameTaken(command.ParentId, folder.Name))
            {
                return Result.Failure(FolderErrors.NameTaken);
            }

            db.Folders.Add(folder);
            await unitOfWork.SaveChangesAsync(token);
            return Result.Success();
        }, cancellationToken);

        return saved.IsFailure ? saved.Error : folder.ToResponse();
    }
}
