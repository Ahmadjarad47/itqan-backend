using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Tracking.Queries.GetProductionPool;

/// <summary>Trees, routes and projects are read in three queries and combined in memory.</summary>
internal sealed class GetProductionPoolQueryHandler(IApplicationDbContext db, TimeProvider time)
    : IQueryHandler<GetProductionPoolQuery, ProductionPoolResponse>
{
    public async ValueTask<Result<ProductionPoolResponse>> Handle(GetProductionPoolQuery query, CancellationToken cancellationToken)
    {
        var projects = await db.Projects.AsNoTracking()
            .Where(p => query.ProjectId == null || p.Id == query.ProjectId)
            .ToDictionaryAsync(p => p.Id, p => (p.Code, p.ProductionQuantity), cancellationToken);
        var projectIds = projects.Keys.ToList();

        var trees = (await db.BomNodes.AsNoTracking().Where(n => projectIds.Contains(n.ProjectId)).ToListAsync(cancellationToken))
            .GroupBy(n => n.ProjectId)
            .ToDictionary(g => g.Key, g => new BomTree(g));
        var makeIds = trees.Values.SelectMany(t => t.Nodes).Where(n => n.Decision == SourcingDecision.Make).Select(n => n.Id).ToList();
        var routes = (await db.Operations.AsNoTracking().Where(o => makeIds.Contains(o.NodeId)).ToListAsync(cancellationToken))
            .ToLookup(o => o.NodeId);

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var items = trees
            .SelectMany(t => t.Value.Nodes.Where(n => n.Decision == SourcingDecision.Make).Select(n => (Tree: t.Value, Node: n)))
            .Select(x =>
            {
                var route = routes[x.Node.Id].ToList();
                var project = projects[x.Node.ProjectId];
                return new PoolItem(
                    x.Node.Id,
                    x.Node.Code,
                    x.Node.Name,
                    x.Node.ProjectId,
                    project.Code,
                    x.Tree.Level(x.Node.Id),
                    route.Count,
                    route.Sum(o => o.PlannedHours),
                    route.Count(o => o.Location == OperationLocation.External),
                    route.Count == 0 ? null : route.Min(o => o.EarliestStart),
                    route.Count == 0 ? null : route.Max(o => o.LatestFinish),
                    Routing.Progress(route),
                    Routing.StateOf(route, today),
                    project.ProductionQuantity * x.Tree.QuantityPerEndProduct(x.Node.Id));
            })
            .OrderBy(i => i.Code, CodeComparer.Instance)
            .ToList();

        var counts = new PoolCounts(
            items.Count,
            items.Count(i => i.State == PoolState.Unplanned),
            items.Count(i => i.State == PoolState.Running),
            items.Count(i => i.State == PoolState.Late),
            items.Count(i => i.State == PoolState.Done));

        return new ProductionPoolResponse(counts, query.State is { } state ? [.. items.Where(i => i.State == state)] : items);
    }
}
