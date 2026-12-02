using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.OperationGroups.Common;
using Erp101.Application.Features.Production.Operations.Common;
using Microsoft.EntityFrameworkCore;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Queries.GetNodeOperations;

internal sealed class GetNodeOperationsQueryHandler(IApplicationDbContext db, TimeProvider time) : IQueryHandler<GetNodeOperationsQuery, NodeRouteResponse>
{
    public async ValueTask<Result<NodeRouteResponse>> Handle(GetNodeOperationsQuery query, CancellationToken cancellationToken)
    {
        var route = await RouteLoader.ForNodeAsync(db, query.NodeId, forChange: false, cancellationToken);
        if (route is null)
        {
            return BomNodeErrors.NotFound;
        }

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var groups = await db.OperationGroups.AsNoTracking().Where(g => g.NodeId == query.NodeId).OrderBy(g => g.Id).ToListAsync(cancellationToken);
        return new NodeRouteResponse(
            route.Node.Id,
            route.Node.Code,
            route.Node.Name,
            route.Node.Decision,
            route.LotSize,
            route.Route.Sum(o => o.PlannedHours),
            Routing.Progress([.. route.Route]),
            Routing.StateOf([.. route.Route], today),
            [.. route.Route.Select(o => o.ToResponse(route.LotSize))],
            [.. groups.Select(g => g.ToResponse(route.Route))]);
    }
}
