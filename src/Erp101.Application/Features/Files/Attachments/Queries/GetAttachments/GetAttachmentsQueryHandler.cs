using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Attachments.Queries.GetAttachments;

internal sealed class GetAttachmentsQueryHandler(IApplicationDbContext db, IUserContext user, IAccessService access)
    : IQueryHandler<GetAttachmentsQuery, IReadOnlyList<AttachmentResponse>>
{
    public async ValueTask<Result<IReadOnlyList<AttachmentResponse>>> Handle(GetAttachmentsQuery query, CancellationToken cancellationToken)
    {
        var allowed = await AttachmentAccess.RequireAsync(db, user, access, query.OwnerType, query.OwnerId, edit: false, cancellationToken);
        if (allowed.IsFailure)
        {
            return allowed.Error;
        }

        var attachments = await db.Attachments.AsNoTracking()
            .Where(a => a.OwnerType == query.OwnerType && a.OwnerId == query.OwnerId
                && (query.SubKey == null || a.SubKey == query.SubKey)
                && (query.SubId == null || a.SubId == query.SubId)
                && (query.OwnerType != AttachmentOwnerType.BomNode || query.All || a.FolderId == query.FolderId) // spec 18: one folder at a time (null = top level)
                && (query.Kind == null ? a.Kind != AttachmentKind.Image : a.Kind == query.Kind)) // spec 10, I7: pictures only when asked for
            .OrderBy(a => a.CreatedAt).ThenBy(a => a.Id)
            .ToListAsync(cancellationToken);
        var names = await AttachmentMapping.UploaderNamesAsync(db, attachments, cancellationToken);
        return attachments.Select(a => a.ToResponse(names)).ToList();
    }
}
