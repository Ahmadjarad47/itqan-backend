using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Tracking.Queries.GetProductionPool;

/// <summary>
/// The components are filtered, counted and paged in the database: there are far more of them than operations. Only the
/// routes (to tell their states), and the trees of the projects on the page (for levels and lot sizes), are read.
/// </summary>
internal sealed class GetProductionPoolQueryHandler(IApplicationDbContext db, TimeProvider time, IUserContext user, IAccessService access)
    : IQueryHandler<GetProductionPoolQuery, ProductionPoolResponse>
{
    public async ValueTask<Result<ProductionPoolResponse>> Handle(GetProductionPoolQuery query, CancellationToken cancellationToken)
    {
        var makes = db.BomNodes.AsNoTracking()
            .Where(n => (n.Decision == SourcingDecision.Make || n.Decision == SourcingDecision.Assemble) && (query.ProjectId == null || n.ProjectId == query.ProjectId));
        var operations = await db.Operations.AsNoTracking().Include(o => o.Consumables)
            .Where(o => makes.Any(n => n.Id == o.NodeId))
            .ToListAsync(cancellationToken);
        var routes = operations.ToLookup(o => o.NodeId);

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var routed = routes.ToDictionary(r => r.Key, r => Routing.StateOf([.. r], today));
        var all = await makes.CountAsync(cancellationToken);
        int In(PoolState state) => routed.Values.Count(s => s == state);
        var counts = new PoolCounts(all, all - routed.Count, In(PoolState.Running), In(PoolState.Late), In(PoolState.Done));

        var shown = makes;
        var total = all;
        if (query.State == PoolState.Unplanned)
        {
            shown = makes.Where(n => !db.Operations.Any(o => o.NodeId == n.Id));
            total = counts.Unplanned;
        }
        else if (query.State is { } state)
        {
            var ids = routed.Where(r => r.Value == state).Select(r => r.Key).ToList();
            shown = makes.Where(n => ids.Contains(n.Id));
            total = ids.Count;
        }

        var page = await shown.OrderBy(n => n.Code).ThenBy(n => n.Id)
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .ToListAsync(cancellationToken);

        var projectIds = page.Select(n => n.ProjectId).Distinct().ToList();
        var projects = await db.Projects.AsNoTracking()
            .Where(p => projectIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => new { p.Code, p.ProductionQuantity }, cancellationToken);
        var trees = (await db.BomNodes.AsNoTracking().Where(n => projectIds.Contains(n.ProjectId)).ToListAsync(cancellationToken))
            .GroupBy(n => n.ProjectId)
            .ToDictionary(g => g.Key, g => new BomTree(g));
        // Costs are for costing.view only, as on the costing screen: production sees the route, not what it costs.
        var seesCost = user.UserId is { } userId && ((await access.GetAsync(userId, cancellationToken))?.Has(Permissions.CostingView) ?? false);
        var groupCosts = await db.OperationGroups.AsNoTracking().ToDictionaryAsync(g => g.Id, g => g.UnitCost, cancellationToken);
        var consumed = page.SelectMany(n => routes[n.Id]).SelectMany(o => o.Consumables.Select(c => c.MaterialId)).Distinct().ToList();
        var materialCosts = await db.Materials.AsNoTracking().Where(m => consumed.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.UnitCost, cancellationToken);

        var items = page.Select(node =>
        {
            var route = routes[node.Id].ToList();
            var project = projects[node.ProjectId];
            var tree = trees[node.ProjectId];
            var lot = project.ProductionQuantity * tree.QuantityPerEndProduct(node.Id);
            return new PoolItem(
                node.Id,
                node.Code,
                node.Name,
                node.ProjectId,
                project.Code,
                tree.Level(node.Id),
                route.Count,
                route.Sum(o => o.PlannedHours),
                route.Count(o => o.Location == OperationLocation.External),
                route.Count == 0 ? null : route.Min(o => o.EarliestStart),
                route.Count == 0 ? null : route.Max(o => o.LatestFinish),
                Routing.Progress(route),
                Routing.StateOf(route, today),
                lot,
                node.Discipline,
                seesCost ? Math.Round(OperationCosting.RouteUnitCost(route, groupCosts, materialCosts, lot), 2) : null);
        }).ToList();

        var totals = new PoolTotals(
            all,
            operations.Count,
            operations.Sum(o => o.PlannedHours),
            operations.Count(o => o.Location == OperationLocation.External));

        return new ProductionPoolResponse(counts, items, Math.Max(query.Page.Page, 1), query.Page.Take, total, totals);
    }
}
