using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Costing.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Erp101.Domain.People;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Costing.Queries.GetProjectCosting;

/// <summary>One project's tree, routes, materials and purchases, each read once; the arithmetic is the domain's.</summary>
internal sealed class GetProjectCostingQueryHandler(IApplicationDbContext db, IUserContext user, IAccessService access)
    : IQueryHandler<GetProjectCostingQuery, ProjectCostingResponse>
{
    public async ValueTask<Result<ProjectCostingResponse>> Handle(GetProjectCostingQuery query, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking()
            .Where(p => p.Id == query.ProjectId)
            .Select(p => new { p.Id, p.ProductionQuantity })
            .FirstOrDefaultAsync(cancellationToken);
        if (project is null)
        {
            return ProjectErrors.NotFound;
        }

        var nodes = await db.BomNodes.AsNoTracking().Include(n => n.Materials)
            .Where(n => n.ProjectId == project.Id)
            .ToListAsync(cancellationToken);
        var tree = new BomTree(nodes);
        var routes = (await db.Operations.AsNoTracking().Include(o => o.Consumables)
                .Where(o => db.BomNodes.Any(n => n.Id == o.NodeId && n.ProjectId == project.Id))
                .ToListAsync(cancellationToken))
            .OrderBy(o => o.Sequence)
            .ToLookup(o => o.NodeId);
        var bought = await PurchaseProgress.ByNodeAsync(db, [project.Id], cancellationToken);

        var seesCost = user.UserId is { } id && ((await access.GetAsync(id, cancellationToken))?.Has(Permissions.CostingView) ?? false);

        var used = nodes.SelectMany(n => n.Materials.Select(m => m.MaterialId))
            .Concat(routes.SelectMany(r => r).SelectMany(o => o.Consumables.Select(c => c.MaterialId)))
            .Distinct()
            .ToList();
        var materials = seesCost
            ? await db.Materials.AsNoTracking().Where(m => used.Contains(m.Id))
                .Select(m => new CostingMaterial(m.Id, m.Code, m.Name, m.Unit, m.UnitCost))
                .ToListAsync(cancellationToken)
            : [];
        var prices = materials.ToDictionary(m => m.MaterialId, m => m.UnitCost ?? 0);
        foreach (var price in query.MaterialPrices.Where(p => prices.ContainsKey(p.MaterialId)))
        {
            prices[price.MaterialId] = price.UnitCost;
        }

        // Spec 12, L11: the price of each group of operations (an operation has its own machine and worker prices).
        var groupCosts = seesCost
            ? await db.OperationGroups.AsNoTracking().ToDictionaryAsync(g => g.Id, g => g.UnitCost, cancellationToken)
            : new Dictionary<Guid, decimal>();

        var root = tree.Root;
        IReadOnlyDictionary<Guid, CostLine> lines = seesCost && root is not null
            ? CostRollup.Lines(tree, root.Id, routes, prices, groupCosts, project.ProductionQuantity)
            : new Dictionary<Guid, CostLine>();
        var total = root is not null && lines.TryGetValue(root.Id, out var top) ? top.UnitCost : 0;

        decimal materialCost = 0;
        decimal processCost = 0;
        var result = new List<NodeCosting>(tree.Count);
        foreach (var (node, level) in tree.Flatten())
        {
            var perProduct = tree.QuantityPerEndProduct(node.Id);
            var lot = project.ProductionQuantity * perProduct;
            var quantity = node.IsRoot ? 1 : node.Quantity;
            var line = lines.GetValueOrDefault(node.Id);
            if (line is not null)
            {
                materialCost += line.OwnMaterial * perProduct;
                processCost += line.OperationCost * perProduct;
            }

            var steps = routes[node.Id].Select(o =>
            {
                var progress = Round(OperationCosting.Progress(o, lot));
                if (!seesCost)
                {
                    return new RouteStepCosting(o.Id, progress, null, null, null, null);
                }

                // A group is priced once: its first operation carries the group's price, the others show nothing.
                var cost = o.GroupId is { } group
                    ? (routes[node.Id].Where(m => m.GroupId == group).MinBy(m => m.Sequence)?.Id == o.Id
                        ? new OperationCost(0, 0, groupCosts.GetValueOrDefault(group))
                        : default)
                    : OperationCosting.Breakdown(o, prices, lot);
                return new RouteStepCosting(o.Id, progress, Round(cost.Labour), Round(cost.Consumables), Round(cost.Subcontract), Round(cost.Total), o.GroupId);
            }).ToList();

            result.Add(new NodeCosting(
                node.Id,
                node.ParentId,
                node.Code,
                node.Name,
                level,
                quantity,
                lot,
                node.Decision,
                Round(ProgressRollup.Of(tree, node.Id, routes, bought, project.ProductionQuantity)),
                line is null ? null : Round(line.OwnMaterial),
                line is null ? null : Round(line.ChildrenCost),
                line is null ? null : Round(line.OperationCost),
                line is null ? null : Round(line.UnitCost),
                line is null ? null : Round(line.UnitCost * quantity),
                line is null ? null : total == 0 ? 0 : Math.Round(line.UnitCost * perProduct / total, 4),
                steps));
        }

        // B8: a bought component is priced by the warehouse materials assigned to it; none, or one the warehouse has no price for, leaves it unpriced.
        var simulated = query.MaterialPrices.Select(p => p.MaterialId).ToHashSet();
        var unpriced = materials.Where(m => m.UnitCost is null && !simulated.Contains(m.MaterialId)).Select(m => m.MaterialId).ToHashSet();
        IReadOnlyList<Guid> missing = seesCost
            ? [.. tree.Nodes
                .Where(n => n.Decision == SourcingDecision.Buy && (n.Materials.Count == 0 || n.Materials.Any(m => unpriced.Contains(m.MaterialId))))
                .Select(n => n.Id)]
            : [];

        return new ProjectCostingResponse(
            project.Id,
            project.ProductionQuantity,
            seesCost ? Round(total) : null,
            seesCost ? Round(total * project.ProductionQuantity) : null,
            seesCost ? Round(materialCost) : null,
            seesCost ? Round(processCost) : null,
            result,
            [.. materials.OrderBy(m => m.Code, CodeComparer.Instance).Select(m => m with { UnitCost = seesCost ? prices[m.MaterialId] : null })],
            missing);
    }

    private static decimal Round(decimal value) => Math.Round(value, 4);
}
