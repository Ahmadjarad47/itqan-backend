using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Abstractions.Storage;
using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Application.Features.Files.Attachments.Queries.DownloadAttachment;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Attachments.Queries.GetAttachmentPreview;

internal sealed class GetAttachmentPreviewQueryHandler(IApplicationDbContext db, IFileStorage storage, IUserContext user, IAccessService access)
    : IQueryHandler<GetAttachmentPreviewQuery, FileDownload>
{
    public const string DxfContentType = "application/dxf";

    public async ValueTask<Result<FileDownload>> Handle(GetAttachmentPreviewQuery query, CancellationToken cancellationToken)
    {
        var attachment = await db.Attachments.AsNoTracking().SingleOrDefaultAsync(a => a.Id == query.Id, cancellationToken);
        if (attachment is null)
        {
            return FileErrors.NotFound;
        }

        var allowed = await AttachmentAccess.RequireAsync(db, user, access, attachment.OwnerType, attachment.OwnerId, edit: false, cancellationToken);
        if (allowed.IsFailure)
        {
            return allowed.Error;
        }

        if (attachment.PreviewStatus != PreviewStatus.Ready || attachment.PreviewKey is not { } key)
        {
            return FileErrors.NoPreview;
        }

        var opened = await storage.OpenReadAsync(key, cancellationToken);
        if (opened.IsFailure)
        {
            return opened.Error;
        }

        var name = Path.GetFileNameWithoutExtension(attachment.FileName) + ".dxf";
        return new FileDownload(opened.Value, name, DxfContentType, opened.Value.CanSeek ? opened.Value.Length : -1);
    }
}
