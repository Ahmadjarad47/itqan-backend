using Erp101.Application.Abstractions.Data;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Versioning.Common;

/// <summary>
/// Spec 13: removes the versions, relations and compatibility rows of components that are being deleted, row by row so each
/// shows in the audit log. Frozen configurations keep their own copy of the tree (C13), so they are not touched.
/// </summary>
internal static class VersioningCleanup
{
    public static async Task RemoveForNodesAsync(IApplicationDbContext db, IReadOnlyCollection<Guid> nodeIds, CancellationToken cancellationToken)
    {
        var impacts = await db.NodeImpacts.Where(i => nodeIds.Contains(i.InfluencerNodeId) || nodeIds.Contains(i.AffectedNodeId)).ToListAsync(cancellationToken);
        var versions = await db.NodeVersions.Where(v => nodeIds.Contains(v.NodeId)).ToListAsync(cancellationToken);
        var versionIds = versions.Select(v => v.Id).ToList();
        var links = await db.VersionLinks
            .Where(l => versionIds.Contains(l.InfluencerVersionId) || versionIds.Contains(l.AffectedVersionId))
            .ToListAsync(cancellationToken);
        db.VersionLinks.RemoveRange(links);
        db.NodeImpacts.RemoveRange(impacts);
        db.NodeVersions.RemoveRange(versions);
    }
}
