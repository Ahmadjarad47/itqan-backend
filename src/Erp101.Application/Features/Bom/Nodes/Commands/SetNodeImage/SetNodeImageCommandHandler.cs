using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Abstractions.Storage;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Nodes.Commands.SetNodeImage;

internal sealed class SetNodeImageCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IFileStorage storage, FileLimits limits, IUserContext user)
    : ICommandHandler<SetNodeImageCommand, BomNodeResponse>
{
    public async ValueTask<Result<BomNodeResponse>> Handle(SetNodeImageCommand command, CancellationToken cancellationToken)
    {
        var (node, tree) = await BomNodeLoader.LoadWithTreeAsync(db, command.Id, forChange: true, cancellationToken);
        if (node is null)
        {
            return BomNodeErrors.NotFound;
        }

        if (!node.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var created = Attachment.Create(
            AttachmentOwnerType.BomNode, node.Id, null, AttachmentKind.Image, command.FileName, command.ContentType, command.Size, limits.MaxBytes, user.UserId);
        if (created.IsFailure)
        {
            return created.Error; // I1, I2
        }

        var picture = created.Value;
        var head = new byte[AttachmentRules.ImageHeadLength];
        var read = await command.Content.ReadAtLeastAsync(head, head.Length, throwOnEndOfStream: false, cancellationToken);
        command.Content.Position = 0;
        if (AttachmentRules.DetectImageType(head.AsSpan(0, read)) is not { } detected)
        {
            return FileErrors.ContentMismatch;
        }

        picture.UseDetectedImageType(detected);
        var stored = await storage.PutAsync(picture.StorageKey, command.Content, picture.ContentType, cancellationToken);
        if (stored.IsFailure)
        {
            return stored.Error; // I10
        }

        try
        {
            var previous = await db.Attachments
                .Where(a => a.OwnerType == AttachmentOwnerType.BomNode && a.OwnerId == node.Id && a.Kind == AttachmentKind.Image)
                .ToListAsync(cancellationToken);
            db.Attachments.RemoveRange(previous); // I4: one picture per component; the old objects go after the commit
            db.Attachments.Add(picture);
            node.SetImage(picture.Id);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await storage.DeleteAsync(picture.StorageKey, CancellationToken.None); // no object without its row
            throw;
        }

        return node.ToResponse(tree, await NodeMaterials.LoadAsync(db, node, cancellationToken), await BomNodeOwners.NameAsync(db, node, cancellationToken), await NodeVersionInfos.LoadAsync(db, node, cancellationToken));
    }
}
