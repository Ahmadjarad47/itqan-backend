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
