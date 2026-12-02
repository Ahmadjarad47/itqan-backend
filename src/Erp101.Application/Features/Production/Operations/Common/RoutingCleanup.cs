using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Operations.Common;

/// <summary>
/// R12 and input references: removes operations one by one (each row reaches audit_log) and drops the inputs of
/// other operations that pointed at a removed operation or component (inputs have no foreign key, ERD).
/// Used by operation, component (part 03) and project (part 02) deletes. The caller saves.
/// </summary>
internal static class RoutingCleanup
{
    public static async Task RemoveForNodesAsync(IApplicationDbContext db, IReadOnlyCollection<Guid> nodeIds, CancellationToken cancellationToken)
    {
        var operations = await db.Operations.Include(o => o.Inputs).Where(o => nodeIds.Contains(o.NodeId)).ToListAsync(cancellationToken);
        await RemoveAsync(db, operations, nodeIds, cancellationToken);
        db.OperationGroups.RemoveRange(await db.OperationGroups.Where(g => nodeIds.Contains(g.NodeId)).ToListAsync(cancellationToken)); // spec 12
    }

    /// <summary>
    /// Spec 12, L13: a group that loses a member and is left with one operation is dissolved (that operation is priced alone again).
    /// Call it with the operation being removed, before saving.
    /// </summary>
    public static async Task DissolveSmallGroupAsync(IApplicationDbContext db, RoutingOperation removed, CancellationToken cancellationToken)
    {
        if (removed.GroupId is not { } groupId)
        {
            return;
        }

        var rest = await db.Operations.Where(o => o.GroupId == groupId && o.Id != removed.Id).ToListAsync(cancellationToken);
        if (rest.Count >= 2)
        {
            return;
        }

        foreach (var operation in rest)
        {
            operation.SetGroup(null);
        }

        var group = await db.OperationGroups.SingleOrDefaultAsync(g => g.Id == groupId, cancellationToken);
        if (group is not null)
        {
            db.OperationGroups.Remove(group);
        }
    }

    public static async Task RemoveAsync(
        IApplicationDbContext db, IReadOnlyCollection<RoutingOperation> operations, IReadOnlyCollection<Guid> deletedNodeIds, CancellationToken cancellationToken)
    {
        var removedIds = operations.Select(o => o.Id).ToHashSet();
        var references = removedIds.Concat(deletedNodeIds).ToHashSet();
        if (references.Count > 0)
        {
            var referencing = await db.Operations
                .Include(o => o.Inputs)
                .Where(o => !removedIds.Contains(o.Id) && o.Inputs.Any(i => references.Contains(i.RefId)))
                .ToListAsync(cancellationToken);
            foreach (var operation in referencing)
            {
                operation.RemoveInputsReferencing(references);
            }
        }

        db.Operations.RemoveRange(operations);
    }
}
