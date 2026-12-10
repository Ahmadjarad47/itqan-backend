using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Versioning.Queries.GetProjectItems;

internal sealed class GetProjectItemsQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetProjectItemsQuery, IReadOnlyList<ProjectItemResponse>>
{
    public async ValueTask<Result<IReadOnlyList<ProjectItemResponse>>> Handle(GetProjectItemsQuery query, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == query.ProjectId, cancellationToken))
        {
            return ProjectErrors.NotFound;
        }

        var tree = new BomTree(await db.BomNodes.AsNoTracking().Where(n => n.ProjectId == query.ProjectId).ToListAsync(cancellationToken));
        var nodeIds = tree.Nodes.Select(n => n.Id).ToList();
        var versions = await db.NodeVersions.AsNoTracking().Where(v => nodeIds.Contains(v.NodeId) && !v.Retired).OrderBy(v => v.Number).ToListAsync(cancellationToken);
        var impacts = await db.NodeImpacts.AsNoTracking().Where(i => i.ProjectId == query.ProjectId).ToListAsync(cancellationToken);

        IReadOnlyList<ProjectItemResponse> items = [.. tree.Flatten().Select(row => new ProjectItemResponse(
            row.Node.Id,
            row.Node.Code,
            row.Node.Name,
            row.Level,
            row.Node.Variability,
            row.Node.InfluenceRole,
            row.Node.Criteria,
            [.. versions.Where(v => v.NodeId == row.Node.Id).Select(v => NodeVersion.CodeOf(row.Node.Code, v.Number))],
            row.Node.CurrentVersionId is { } current && versions.Find(v => v.Id == current) is { } currentVersion ? NodeVersion.CodeOf(row.Node.Code, currentVersion.Number) : null,
            impacts.Count(i => i.InfluencerNodeId == row.Node.Id || i.AffectedNodeId == row.Node.Id),
            row.Node.Version))];
        return Result.Success(items);
    }
}
