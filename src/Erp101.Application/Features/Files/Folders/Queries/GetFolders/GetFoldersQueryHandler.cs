using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Application.Features.Files.Folders.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Folders.Queries.GetFolders;

internal sealed class GetFoldersQueryHandler(IApplicationDbContext db, IUserContext user, IAccessService access)
    : IQueryHandler<GetFoldersQuery, IReadOnlyList<FolderResponse>>
{
    public async ValueTask<Result<IReadOnlyList<FolderResponse>>> Handle(GetFoldersQuery query, CancellationToken cancellationToken)
    {
        if (query.OwnerType != AttachmentOwnerType.BomNode)
        {
            return FolderErrors.OwnerNotSupported;
        }

        var allowed = await AttachmentAccess.RequireAsync(db, user, access, query.OwnerType, query.OwnerId, edit: false, cancellationToken); // D8
        if (allowed.IsFailure)
        {
            return allowed.Error;
        }

        var folders = await db.Folders.AsNoTracking().Where(f => f.OwnerType == query.OwnerType && f.OwnerId == query.OwnerId).OrderBy(f => f.Name).ThenBy(f => f.Id).ToListAsync(cancellationToken);
        var fileCounts = await db.Attachments.AsNoTracking()
            .Where(a => a.OwnerType == query.OwnerType && a.OwnerId == query.OwnerId && a.FolderId != null)
            .GroupBy(a => a.FolderId!.Value)
            .Select(g => new { Id = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.Count, cancellationToken);
        var folderCounts = folders.Where(f => f.ParentId != null).GroupBy(f => f.ParentId!.Value).ToDictionary(g => g.Key, g => g.Count());

        return folders.Select(f => f.ToResponse(folderCounts.GetValueOrDefault(f.Id), fileCounts.GetValueOrDefault(f.Id))).ToList();
    }
}
