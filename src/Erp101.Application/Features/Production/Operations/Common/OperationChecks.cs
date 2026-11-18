using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Operations.Common;

internal static class OperationChecks
{
    /// <summary>R2, R3, R5 and R10 for a plan about to be saved. <paramref name="selfId"/> is null for a new operation.</summary>
    public static async Task<Result> CanSaveAsync(
        IApplicationDbContext db,
        RouteContext route,
        OperationPlan plan,
        IReadOnlyList<OperationInputData> inputs,
        Guid? selfId,
        CancellationToken cancellationToken)
    {
        if (plan.EarliestStart > plan.LatestFinish)
        {
            return OperationErrors.InvalidWindow; // R3
        }

        if (route.Route.Any(o => o.Sequence == plan.Sequence && o.Id != selfId))
        {
            return OperationErrors.SequenceTaken; // R2
        }

        if (plan.WorkstationId is { } workstationId && !await db.Workstations.AnyAsync(w => w.Id == workstationId, cancellationToken))
        {
            return OperationErrors.WorkstationNotFound; // R5
        }

        if (plan.DepartmentId is { } departmentId && !await db.Departments.AnyAsync(d => d.Id == departmentId, cancellationToken))
        {
            return OperationErrors.DepartmentNotFound; // R5
        }

        return await InputsAllowedAsync(db, route, plan.Sequence, selfId, inputs, cancellationToken);
    }

    /// <summary>
    /// R10: a component must be below the operation's component; an operation must come earlier in the same route
    /// or belong to the route of a direct child.
    /// </summary>
    private static async Task<Result> InputsAllowedAsync(
        IApplicationDbContext db, RouteContext route, int sequence, Guid? selfId, IReadOnlyList<OperationInputData> inputs, CancellationToken cancellationToken)
    {
        if (inputs.Count == 0)
        {
            return Result.Success();
        }

        var components = route.Tree.Descendants(route.Node.Id).Select(n => n.Id).ToHashSet();
        var children = route.Tree.Children(route.Node.Id).Select(n => n.Id).ToList();
        var operations = route.Route.Where(o => o.Sequence < sequence && o.Id != selfId).Select(o => o.Id).ToHashSet();
        operations.UnionWith(await db.Operations.Where(o => children.Contains(o.NodeId)).Select(o => o.Id).ToListAsync(cancellationToken));
        var materialIds = inputs.Where(i => i.Kind == OperationInputKind.Material).Select(i => i.RefId).ToList();
        var rawMaterials = (await db.Materials
                .Where(m => materialIds.Contains(m.Id) && m.Kind == MaterialKind.Raw)
                .Select(m => m.Id)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var allowed = inputs.All(i => i.Kind switch
        {
            OperationInputKind.Component => components.Contains(i.RefId),
            OperationInputKind.Operation => operations.Contains(i.RefId),
            OperationInputKind.Material => rawMaterials.Contains(i.RefId), // spec 05b, P1
            _ => false,
        });
        return allowed ? Result.Success() : OperationErrors.InvalidInput;
    }

    /// <summary>Spec 05b, P2: consumable cards, each once.</summary>
    public static async Task<Result> ConsumablesAllowedAsync(
        IApplicationDbContext db, IReadOnlyList<OperationConsumableData> consumables, CancellationToken cancellationToken)
    {
        var ids = consumables.Select(c => c.MaterialId).ToList();
        if (ids.Distinct().Count() != ids.Count)
        {
            return OperationErrors.InvalidConsumable;
        }

        var found = await db.Materials.CountAsync(m => ids.Contains(m.Id) && m.Kind == MaterialKind.Consumable, cancellationToken);
        return found == ids.Count ? Result.Success() : OperationErrors.InvalidConsumable;
    }
}
