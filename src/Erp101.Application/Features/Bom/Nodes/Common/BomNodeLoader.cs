using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Bom;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Nodes.Common;

internal static class BomNodeLoader
{
    /// <summary>
    /// The node and its whole project tree. Tracked when <paramref name="forChange"/> is true, so the handler can
    /// change or remove nodes and save. A project tree is hundreds of rows at most, loaded in one query.
    /// </summary>
    public static async Task<(BomNode? Node, BomTree Tree)> LoadWithTreeAsync(
        IApplicationDbContext db, Guid nodeId, bool forChange, CancellationToken cancellationToken)
    {
        var projectId = await db.BomNodes.Where(n => n.Id == nodeId).Select(n => (Guid?)n.ProjectId).SingleOrDefaultAsync(cancellationToken);
        if (projectId is null)
        {
            return (null, new BomTree([]));
        }

        var nodes = forChange ? db.BomNodes : db.BomNodes.AsNoTracking();
        var tree = new BomTree(await nodes.Include(n => n.Materials).Where(n => n.ProjectId == projectId).ToListAsync(cancellationToken));
        return (tree.Node(nodeId), tree);
    }
}
