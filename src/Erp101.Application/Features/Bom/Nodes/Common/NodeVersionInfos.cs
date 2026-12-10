using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Bom;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Nodes.Common;

internal static class NodeVersionInfos
{
    /// <summary>The node's active version count and the code of its current version (spec 19, K1).</summary>
    public static async Task<NodeVersionInfo> LoadAsync(IApplicationDbContext db, BomNode node, CancellationToken cancellationToken)
    {
        var versions = await db.NodeVersions.AsNoTracking().Where(v => v.NodeId == node.Id && !v.Retired)
            .Select(v => new { v.Id, v.Number })
            .ToListAsync(cancellationToken);
        var current = node.CurrentVersionId is { } id ? versions.Find(v => v.Id == id) : null;
        return new NodeVersionInfo(current is null ? null : NodeVersion.CodeOf(node.Code, current.Number), versions.Count);
    }
}
