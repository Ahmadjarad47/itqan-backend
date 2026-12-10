using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Abstractions.Office;
using Erp101.Application.Abstractions.Storage;
using Erp101.Application.Features.Files.Attachments.Queries.DownloadAttachment;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Attachments.Queries.GetOfficeContent;

internal sealed class GetOfficeContentQueryHandler(IApplicationDbContext db, IFileStorage storage, IOfficeTokens tokens, OfficeSettings office)
    : IQueryHandler<GetOfficeContentQuery, FileDownload>
{
    public async ValueTask<Result<FileDownload>> Handle(GetOfficeContentQuery query, CancellationToken cancellationToken)
    {
        if (!office.Enabled)
        {
            return FileErrors.OfficeNotAvailable;
        }

        if (tokens.Verify(query.Token, query.Id, OfficePurpose.Content) is null)
        {
            return FileErrors.OfficeTokenInvalid;
        }

        var attachment = await db.Attachments.AsNoTracking().SingleOrDefaultAsync(a => a.Id == query.Id, cancellationToken);
        if (attachment is null)
        {
            return FileErrors.NotFound;
        }

        var opened = await storage.OpenReadAsync(attachment.StorageKey, cancellationToken);
        return opened.IsFailure ? opened.Error : new FileDownload(opened.Value, attachment.FileName, AttachmentRules.ContentTypeFor(attachment.FileName), attachment.Size);
    }
}
