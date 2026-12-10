using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Abstractions.Storage;
using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Attachments.Commands.UploadAttachment;

internal sealed class UploadAttachmentCommandHandler(
    IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, IFileStorage storage, FileLimits limits, IUserContext user, IAccessService access)
    : ICommandHandler<UploadAttachmentCommand, AttachmentResponse>
{
    public async ValueTask<Result<AttachmentResponse>> Handle(UploadAttachmentCommand command, CancellationToken cancellationToken)
    {
        if (command.Kind == AttachmentKind.Image)
        {
            return FileErrors.UseImageEndpoint; // spec 10, I3
        }

        var caller = await AttachmentAccess.RequireAsync(db, user, access, command.OwnerType, command.OwnerId, edit: true, cancellationToken);
        if (caller.IsFailure)
        {
            return caller.Error;
        }

        if (!await AttachmentAccess.OwnerExistsAsync(db, command.OwnerType, command.OwnerId, cancellationToken))
        {
            return FileErrors.OwnerNotFound; // A3
        }

        // F3: the allowed extensions of the kind are the stored ones; no row falls back to the built-in list.
        var allowed = await db.FileTypeRules.AsNoTracking().Where(r => r.Kind == command.Kind).Select(r => r.Extensions).SingleOrDefaultAsync(cancellationToken);

        var created = Attachment.Create(
            command.OwnerType, command.OwnerId, command.SubKey, command.Kind, command.FileName, command.ContentType, command.Size, limits.MaxBytes, caller.Value, subId: command.SubId, allowedExtensions: allowed);
        if (created.IsFailure)
        {
            return created.Error; // A1, A2, A3
        }

        if (command.SubId is { } subId && !await AttachmentAccess.SubOwnerExistsAsync(db, command.OwnerId, command.SubKey, subId, cancellationToken))
        {
            return FileErrors.OwnerNotFound; // spec 11, T24
        }

        // The bytes go up first, so no transaction stays open for the length of an upload.
        var attachment = created.Value;
        var stored = await storage.PutAsync(attachment.StorageKey, command.Content, attachment.ContentType, cancellationToken);
        if (stored.IsFailure)
        {
            return stored.Error; // A7
        }

        Result saved;
        try
        {
            saved = await unitOfWork.InTransactionAsync(async token =>
            {
                // Uploads to one record take turns, so two of them cannot both see room for one more file.
                await locks.LockAsync("files:owner", command.OwnerId, token);
                var count = await db.Attachments.CountAsync(
                    a => a.OwnerType == command.OwnerType && a.OwnerId == command.OwnerId && a.SubKey == command.SubKey && a.SubId == command.SubId && a.Kind != AttachmentKind.Image,
                    token); // spec 10, I7
                if (count >= AttachmentRules.MaxPerOwner)
                {
                    return Result.Failure(FileErrors.TooMany); // A2
                }

                db.Attachments.Add(attachment);
                await unitOfWork.SaveChangesAsync(token);
                return Result.Success();
            }, cancellationToken);
        }
        catch
        {
            await storage.DeleteAsync(attachment.StorageKey, CancellationToken.None); // A3: no object without its row
            throw;
        }

        if (saved.IsFailure)
        {
            await storage.DeleteAsync(attachment.StorageKey, CancellationToken.None);
            return saved.Error;
        }

        return attachment.ToResponse(await AttachmentMapping.UploaderNamesAsync(db, [attachment], cancellationToken));
    }
}
