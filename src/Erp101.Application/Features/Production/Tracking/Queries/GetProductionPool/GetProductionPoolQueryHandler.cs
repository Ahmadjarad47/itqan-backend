using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Tracking.Queries.GetProductionPool;

/// <summary>
/// The components are filtered, counted and paged in the database: there are far more of them than operations. Only the
/// routes (to tell their states), and the trees of the projects on the page (for levels and lot sizes), are read.
/// </summary>
internal sealed class GetProductionPoolQueryHandler(IApplicationDbContext db, TimeProvider time)
    : IQueryHandler<GetProductionPoolQuery, ProductionPoolResponse>
{
    public async ValueTask<Result<ProductionPoolResponse>> Handle(GetProductionPoolQuery query, CancellationToken cancellationToken)
    {
        var makes = db.BomNodes.AsNoTracking()
            .Where(n => n.Decision == SourcingDecision.Make && (query.ProjectId == null || n.ProjectId == query.ProjectId));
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
        var rates = await db.Workstations.AsNoTracking().ToDictionaryAsync(w => w.Id, w => w.HourlyRate, cancellationToken);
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
                Math.Round(route.Sum(o => OperationCosting.UnitCost(
                    o, o.WorkstationId is { } station ? rates.GetValueOrDefault(station) : 0, materialCosts, lot)), 2));
        }).ToList();

        var totals = new PoolTotals(
            all,
            operations.Count,
            operations.Sum(o => o.PlannedHours),
            operations.Count(o => o.Location == OperationLocation.External));

        return new ProductionPoolResponse(counts, items, Math.Max(query.Page.Page, 1), query.Page.Take, total, totals);
    }
}
