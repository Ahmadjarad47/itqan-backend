using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Bom.Costing.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Projects.Queries.GetProjectCards;

/// <summary>Only the trees of the page's projects are read, each kind of record in one query.</summary>
internal sealed class GetProjectCardsQueryHandler(IApplicationDbContext db, IUserContext user, IAccessService access)
    : IQueryHandler<GetProjectCardsQuery, ProjectCardsResponse>
{
    public async ValueTask<Result<ProjectCardsResponse>> Handle(GetProjectCardsQuery query, CancellationToken cancellationToken)
    {
        var perProgram = await db.Projects.AsNoTracking()
            .Where(p => p.Kind == query.Kind)
            .GroupBy(p => p.ProgramId)
            .Select(g => new { ProgramId = g.Key, Projects = g.Count() })
            .ToListAsync(cancellationToken);
        var counts = new ProjectCardCounts(
            perProgram.Sum(g => g.Projects),
            perProgram.Where(g => g.ProgramId is null).Sum(g => g.Projects),
            [.. perProgram.Where(g => g.ProgramId is not null).Select(g => new ProgramProjectCount(g.ProgramId!.Value, g.Projects))]);

        var matching = db.Projects.AsNoTracking()
            .Where(p => p.Kind == query.Kind)
            .Where(p => query.ProgramId == null || p.ProgramId == query.ProgramId)
            .Where(p => !query.WithoutProgram || p.ProgramId == null);
        var total = await matching.CountAsync(cancellationToken);
        var projects = await matching.OrderBy(p => p.Code).Skip(query.Page.Skip).Take(query.Page.Take).ToListAsync(cancellationToken);
        var ids = projects.Select(p => p.Id).ToList();

        var models = (await db.ProjectModels.AsNoTracking()
                .Where(m => ids.Contains(m.ProjectId))
                .Select(m => new { m.ProjectId, Units = m.Units.Count })
                .ToListAsync(cancellationToken))
            .ToLookup(m => m.ProjectId, m => m.Units);

        var nodes = await db.BomNodes.AsNoTracking().Include(n => n.Materials)
            .Where(n => ids.Contains(n.ProjectId))
            .ToListAsync(cancellationToken);
        var trees = nodes.GroupBy(n => n.ProjectId).ToDictionary(g => g.Key, g => new BomTree(g));

        var routes = (await db.Operations.AsNoTracking().Include(o => o.Consumables)
                .Where(o => db.BomNodes.Any(n => n.Id == o.NodeId && ids.Contains(n.ProjectId)))
                .ToListAsync(cancellationToken))
            .ToLookup(o => o.NodeId);

        var bought = await PurchaseProgress.ByNodeAsync(db, ids, cancellationToken);

        var seesCost = user.UserId is { } id && ((await access.GetAsync(id, cancellationToken))?.Has(Permissions.CostingView) ?? false);
        var materialCosts = new Dictionary<Guid, decimal>();
        var groupCosts = new Dictionary<Guid, decimal>();
        if (seesCost)
        {
            var used = nodes.SelectMany(n => n.Materials.Select(m => m.MaterialId))
                .Concat(routes.SelectMany(r => r).SelectMany(o => o.Consumables.Select(c => c.MaterialId)))
                .Distinct()
                .ToList();
            materialCosts = await db.Materials.AsNoTracking().Where(m => used.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id, m => m.UnitCost, cancellationToken);
            groupCosts = await db.OperationGroups.AsNoTracking().ToDictionaryAsync(g => g.Id, g => g.UnitCost, cancellationToken);
        }

        var sourceIds = projects.Select(p => p.SourceProjectId).OfType<Guid>().Distinct().ToList();
        var sourceCodes = await db.Projects.AsNoTracking().Where(s => sourceIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.Code, cancellationToken);

        var cards = projects.Select(p =>
        {
            var tree = trees.GetValueOrDefault(p.Id);
            var top = tree?.Root;
            return new ProjectCard(
                p.Id,
                p.Code,
                p.Name,
                p.Customer,
                p.ProgramId,
                p.Status,
                p.DueDate,
                p.ProductionQuantity,
                top?.Id,
                top is null ? 0 : tree!.Depth() + 1,
                top is null ? 0 : tree!.Children(top.Id).Count,
                models[p.Id].Count(),
                models[p.Id].Sum(),
                tree?.Count ?? 0,
                top?.ImageId,
                top?.Discipline,
                top is null ? 0 : Math.Round(ProgressRollup.Of(tree!, top.Id, routes, bought, p.ProductionQuantity), 2),
                !seesCost ? null : top is null ? 0 : Math.Round(CostRollup.UnitCost(tree!, top.Id, routes, materialCosts, groupCosts, p.ProductionQuantity), 2),
                p.Kind,
                p.SourceProjectId,
                p.SourceProjectId is { } sourceId ? sourceCodes.GetValueOrDefault(sourceId) : null,
                p.CopyNumber);
        }).ToList();

        return new ProjectCardsResponse(counts, new PagedList<ProjectCard>(cards, Math.Max(query.Page.Page, 1), query.Page.Take, total));
    }
}
