using Erp101.Application.Abstractions.Data;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Nodes.Common;

/// <summary>
/// One lock per project for every change of its tree's shape (adding a component, deleting one, deleting the project), taken inside
/// the transaction before the tree is read. Without it, a component added while its parent was being deleted stayed under the
/// deleted parent (an orphan), and components added at the same moment under one parent got the same suggested code (409).
/// Edits that do not change the shape (name, quantity, decision) do not take it: their ETag guards them.
/// </summary>
internal static class BomTreeLock
{
    public const string Resource = "bom:tree";

    /// <summary>Locks the tree of the project that holds <paramref name="nodeId"/>. False when the node does not exist (or is deleted).</summary>
    public static async Task<bool> LockForNodeAsync(IApplicationDbContext db, IDbLocks locks, Guid nodeId, CancellationToken cancellationToken)
    {
        var projectId = await db.BomNodes.AsNoTracking().Where(n => n.Id == nodeId).Select(n => (Guid?)n.ProjectId).SingleOrDefaultAsync(cancellationToken);
        if (projectId is null)
        {
            return false;
        }

        await locks.LockAsync(Resource, projectId, cancellationToken);
        return true;
    }

    public static Task LockProjectAsync(IDbLocks locks, Guid projectId, CancellationToken cancellationToken) =>
        locks.LockAsync(Resource, projectId, cancellationToken);
}
