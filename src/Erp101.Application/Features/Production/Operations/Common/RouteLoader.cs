using Erp101.Application.Abstractions.Data;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Operations.Common;

internal static class RouteLoader
{
    /// <summary>
    /// The component's route (with inputs), its tree and its project's production quantity. Operations are tracked
    /// when <paramref name="forChange"/> is true so the handler can change any of them (rework touches several).
    /// </summary>
    public static async Task<RouteContext?> ForNodeAsync(IApplicationDbContext db, Guid nodeId, bool forChange, CancellationToken cancellationToken)
    {
        var (node, tree) = await BomNodeLoader.LoadWithTreeAsync(db, nodeId, forChange: false, cancellationToken);
        if (node is null)
        {
            return null;
        }

        var quantity = await db.Projects.Where(p => p.Id == node.ProjectId).Select(p => p.ProductionQuantity).SingleAsync(cancellationToken);
        var operations = forChange ? db.Operations : db.Operations.AsNoTracking();
        var route = await operations.Include(o => o.Inputs).Include(o => o.Consumables).Where(o => o.NodeId == nodeId).OrderBy(o => o.Sequence).ToListAsync(cancellationToken);
        return new RouteContext(node, tree, quantity, route);
    }

    /// <summary>The operation and its whole route.</summary>
    public static async Task<(RoutingOperation? Operation, RouteContext? Route)> ForOperationAsync(
        IApplicationDbContext db, Guid operationId, bool forChange, CancellationToken cancellationToken)
    {
        var nodeId = await db.Operations.Where(o => o.Id == operationId).Select(o => (Guid?)o.NodeId).SingleOrDefaultAsync(cancellationToken);
        if (nodeId is null)
        {
            return (null, null);
        }

        var route = await ForNodeAsync(db, nodeId.Value, forChange, cancellationToken);
        return (route?.Route.Single(o => o.Id == operationId), route);
    }
}
