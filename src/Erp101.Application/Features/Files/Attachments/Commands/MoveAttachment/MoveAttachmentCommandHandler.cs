using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Application.Features.Files.Folders.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Attachments.Commands.MoveAttachment;

internal sealed class MoveAttachmentCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, IUserContext user, IAccessService access)
    : ICommandHandler<MoveAttachmentCommand, AttachmentResponse>
{
    public async ValueTask<Result<AttachmentResponse>> Handle(MoveAttachmentCommand command, CancellationToken cancellationToken)
    {
        var attachment = await db.Attachments.SingleOrDefaultAsync(a => a.Id == command.Id, cancellationToken);
        if (attachment is null)
        {
            return FileErrors.NotFound;
        }

        var allowed = await AttachmentAccess.RequireAsync(db, user, access, attachment.OwnerType, attachment.OwnerId, edit: true, cancellationToken);
        if (allowed.IsFailure)
        {
            return allowed.Error;
        }

        if (attachment.Kind == AttachmentKind.Image)
        {
            return FileErrors.UseImageEndpoint; // a picture stays outside folders
        }

        if (!attachment.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var saved = await unitOfWork.InTransactionAsync(async token =>
        {
            await locks.LockAsync("files:owner", attachment.OwnerId, token);
            // The tracker is empty inside the transaction: load the row again and change that one.
            var current = await db.Attachments.SingleOrDefaultAsync(a => a.Id == command.Id, token);
            if (current is null)
            {
                return Result.Failure(FileErrors.NotFound);
            }

            if (!current.HasVersion(command.ExpectedVersion))
            {
                return Result.Failure(Error.StaleVersion);
            }

            attachment = current;
            var tree = await FolderTree.LoadAsync(db, AttachmentOwnerType.BomNode, attachment.OwnerId, token);
            var target = await FolderAccess.CheckTargetAsync(db, tree, command.FolderId, token); // D3
            if (target.IsFailure)
            {
                return target;
            }

            if (attachment.FolderId != command.FolderId)
            {
                var count = await db.Attachments.CountAsync(
                    a => a.OwnerType == attachment.OwnerType && a.OwnerId == attachment.OwnerId && a.FolderId == command.FolderId && a.Kind != AttachmentKind.Image, token);
                if (count >= AttachmentRules.MaxPerFolder)
                {
                    return Result.Failure(FileErrors.TooMany); // D2
                }
            }

            var moved = attachment.MoveTo(command.FolderId);
            if (moved.IsFailure)
            {
                return moved;
            }

            await unitOfWork.SaveChangesAsync(token);
            return Result.Success();
        }, cancellationToken);

        return saved.IsFailure ? saved.Error : attachment.ToResponse(await AttachmentMapping.UploaderNamesAsync(db, [attachment], cancellationToken));
    }
}
