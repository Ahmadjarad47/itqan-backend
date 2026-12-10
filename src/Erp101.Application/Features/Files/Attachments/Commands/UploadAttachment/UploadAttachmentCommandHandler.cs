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

        if (command.FolderId is not null && command.OwnerType != AttachmentOwnerType.BomNode)
        {
            return FolderErrors.OwnerNotSupported; // D2
        }

        // F3: the allowed extensions of each kind are the stored ones; no row falls back to the built-in list.
        var rules = await db.FileTypeRules.AsNoTracking().ToDictionaryAsync(r => r.Kind, r => (IReadOnlyCollection<string>)r.Extensions, cancellationToken);
        var kind = command.Kind;
        if (kind is null)
        {
            if (command.OwnerType != AttachmentOwnerType.BomNode)
            {
                kind = AttachmentKind.Document;
            }
            else
            {
                var name = AttachmentRules.CleanName(command.FileName);
                if (name.IsFailure)
                {
                    return name.Error;
                }

                kind = AttachmentRules.InferKind(name.Value, rules);
                if (kind is null)
                {
                    return FileErrors.ExtensionNotAllowedAnywhere(AttachmentRules.AllowedForInference(rules)); // D5
                }
            }
        }

        var created = Attachment.Create(
            command.OwnerType, command.OwnerId, command.SubKey, kind.Value, command.FileName, command.ContentType, command.Size, limits.MaxBytes, caller.Value,
            subId: command.SubId, allowedExtensions: rules.GetValueOrDefault(kind.Value), folderId: command.FolderId);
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
                if (command.OwnerType == AttachmentOwnerType.BomNode)
                {
                    // Spec 18, D2: a component's files are counted per folder; the folder must still exist and be this component's.
                    if (command.FolderId is { } folderId
                        && !await db.Folders.AnyAsync(f => f.Id == folderId && f.OwnerType == command.OwnerType && f.OwnerId == command.OwnerId, token))
                    {
                        return Result.Failure(FolderErrors.NotFound);
                    }

                    var inFolder = await db.Attachments.CountAsync(
                        a => a.OwnerType == command.OwnerType && a.OwnerId == command.OwnerId && a.FolderId == command.FolderId && a.Kind != AttachmentKind.Image, token);
                    if (inFolder >= AttachmentRules.MaxPerFolder)
                    {
                        return Result.Failure(FileErrors.TooMany);
                    }
                }
                else
                {
                    var count = await db.Attachments.CountAsync(
                        a => a.OwnerType == command.OwnerType && a.OwnerId == command.OwnerId && a.SubKey == command.SubKey && a.SubId == command.SubId && a.Kind != AttachmentKind.Image,
                        token); // spec 10, I7
                    if (count >= AttachmentRules.MaxPerOwner)
                    {
                        return Result.Failure(FileErrors.TooMany); // A2
                    }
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
