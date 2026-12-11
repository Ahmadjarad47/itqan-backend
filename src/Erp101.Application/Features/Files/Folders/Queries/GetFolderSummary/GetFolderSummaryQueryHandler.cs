using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Folders.Queries.GetFolderSummary;

internal sealed class GetFolderSummaryQueryHandler(IApplicationDbContext db, IUserContext user, IAccessService access)
    : IQueryHandler<GetFolderSummaryQuery, IReadOnlyList<FolderSummaryResponse>>
{
    public async ValueTask<Result<IReadOnlyList<FolderSummaryResponse>>> Handle(GetFolderSummaryQuery query, CancellationToken cancellationToken)
    {
        var ids = query.OwnerIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return FolderErrors.SummaryIdsRequired;
        }

        if (ids.Count > FolderRules.MaxSummaryIds)
        {
            return FolderErrors.SummaryTooMany;
        }

        if (user.UserId is not { } userId)
        {
            return Error.Unauthorized("Auth.Required", "سجّل الدخول أولاً.");
        }

        // D8: projects.view (and production.view, which reads the drawings it builds from) sees every component; procurement.view
        // only the components being bought (spec 11, T3). A caller with none gets 403 like GetFolders; ids the caller may not see,
        // or that do not exist, are left out.
        var current = await access.GetAsync(userId, cancellationToken);
        var visible = db.BomNodes.AsNoTracking().Where(n => ids.Contains(n.Id));
        if (current?.Has(Permissions.ProjectsView) != true && current?.Has(Permissions.ProductionView) != true)
        {
            if (current?.Has(Permissions.ProcurementView) != true)
            {
                return FileErrors.Forbidden;
            }

            visible = visible.Where(n => db.PurchaseRequests.Any(p => p.NodeId == n.Id));
        }

        var allowed = await visible.Select(n => n.Id).ToListAsync(cancellationToken);
        var folderCounts = await db.Folders.AsNoTracking()
            .Where(f => f.OwnerType == AttachmentOwnerType.BomNode && allowed.Contains(f.OwnerId) && f.ParentId == null)
            .GroupBy(f => f.OwnerId)
            .Select(g => new { Id = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.Count, cancellationToken);
        var fileCounts = await db.Attachments.AsNoTracking()
            .Where(a => a.OwnerType == AttachmentOwnerType.BomNode && allowed.Contains(a.OwnerId) && a.FolderId == null && a.Kind != AttachmentKind.Image)
            .GroupBy(a => a.OwnerId)
            .Select(g => new { Id = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.Count, cancellationToken);

        return allowed.Select(id => new FolderSummaryResponse(id, folderCounts.GetValueOrDefault(id), fileCounts.GetValueOrDefault(id))).ToList();
    }
}
