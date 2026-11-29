using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Abstractions.Storage;
using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Attachments.Queries.DownloadAttachment;

internal sealed class DownloadAttachmentQueryHandler(IApplicationDbContext db, IFileStorage storage, IUserContext user, IAccessService access)
    : IQueryHandler<DownloadAttachmentQuery, FileDownload>
{
    public async ValueTask<Result<FileDownload>> Handle(DownloadAttachmentQuery query, CancellationToken cancellationToken)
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

        var opened = await storage.OpenReadAsync(attachment.StorageKey, cancellationToken);
        return opened.IsFailure ? opened.Error : new FileDownload(opened.Value, attachment.FileName, AttachmentRules.ContentTypeFor(attachment.FileName), attachment.Size);
    }
}
