using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Attachments.Queries.GetAttachmentById;

internal sealed class GetAttachmentByIdQueryHandler(IApplicationDbContext db, IUserContext user, IAccessService access)
    : IQueryHandler<GetAttachmentByIdQuery, AttachmentResponse>
{
    public async ValueTask<Result<AttachmentResponse>> Handle(GetAttachmentByIdQuery query, CancellationToken cancellationToken)
    {
        var attachment = await db.Attachments.AsNoTracking().SingleOrDefaultAsync(a => a.Id == query.Id, cancellationToken);
        if (attachment is null)
        {
            return FileErrors.NotFound;
        }

        var allowed = await AttachmentAccess.RequireAsync(db, user, access, attachment.OwnerType, attachment.OwnerId, edit: false, cancellationToken);
        return allowed.IsFailure
            ? allowed.Error
            : attachment.ToResponse(await AttachmentMapping.UploaderNamesAsync(db, [attachment], cancellationToken));
    }
}
