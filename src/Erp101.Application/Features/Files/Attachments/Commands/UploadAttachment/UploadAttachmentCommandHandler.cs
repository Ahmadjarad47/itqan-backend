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
    IApplicationDbContext db, IUnitOfWork unitOfWork, IFileStorage storage, FileLimits limits, IUserContext user, IAccessService access)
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

        var created = Attachment.Create(
            command.OwnerType, command.OwnerId, command.SubKey, command.Kind, command.FileName, command.ContentType, command.Size, limits.MaxBytes, caller.Value);
        if (created.IsFailure)
        {
            return created.Error; // A1, A2, A3
        }

        var attachment = created.Value;
        var count = await db.Attachments.CountAsync(
            a => a.OwnerType == command.OwnerType && a.OwnerId == command.OwnerId && a.SubKey == command.SubKey && a.Kind != AttachmentKind.Image, cancellationToken); // spec 10, I7
        if (count >= AttachmentRules.MaxPerOwner)
        {
            return FileErrors.TooMany; // A2
        }

        var stored = await storage.PutAsync(attachment.StorageKey, command.Content, attachment.ContentType, cancellationToken);
        if (stored.IsFailure)
        {
            return stored.Error; // A7
        }

        try
        {
            db.Attachments.Add(attachment);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await storage.DeleteAsync(attachment.StorageKey, CancellationToken.None); // A3: no object without its row
            throw;
        }

        return attachment.ToResponse(await AttachmentMapping.UploaderNamesAsync(db, [attachment], cancellationToken));
    }
}
