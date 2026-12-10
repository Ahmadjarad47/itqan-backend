using Erp101.Application.Abstractions.Data;
using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

/// <summary>Spec 13: turns a <see cref="ConfigurationResolution"/> into what the screen shows. Nothing is saved.</summary>
internal static class ConfigurationPreviews
{
    public static async Task<ConfigurationPreviewResponse> BuildAsync(
        IApplicationDbContext db, ProjectVersioning versioning, ConfigurationResolution resolution, int quantity, CancellationToken cancellationToken)
    {
        var components = resolution.Components.Select(c =>
        {
            var node = versioning.Nodes[c.NodeId];
            var versions = versioning.ActiveVersions(node.Id)
                .Select(v => new ConfigurationVersionOption(v.Id, versioning.CodeOf(v), v.Number, v.Description, c.Available.Contains(v.Id)))
                .ToList();
            // Spec 19, K2: the current version when it fits the picks, else the newest fitting one (C11).
            var suggested = node.CurrentVersionId is { } currentId && c.Available.Contains(currentId)
                ? currentId
                : c.Available.Select(versioning.Version).OfType<NodeVersion>().OrderByDescending(v => v.Number).FirstOrDefault()?.Id;
            return new ResolvedComponentResponse(
                node.Id,
                node.Code,
                node.Name,
                node.InfluenceRole,
                c.Status,
                versions,
                c.Selected,
                c.Automatic,
                suggested,
                [.. c.Blockers.Select(b => versioning.Nodes[b]).Select(b => new ImpactNodeRef(b.Id, b.Code, b.Name, b.Variability))]);
        }).ToList();

        if (!resolution.Complete)
        {
            return new ConfigurationPreviewResponse(components, false, [], [], []);
        }

        var plan = await RequirementPlanner.PlanAsync(db, versioning, resolution.Selections, quantity, cancellationToken);
        var ids = plan.Needs.Select(n => n.MaterialId).ToList();
        var cards = await db.Materials.AsNoTracking().Include(m => m.Locations).Where(m => ids.Contains(m.Id)).ToDictionaryAsync(m => m.Id, cancellationToken);

        var requirements = new List<RequirementResponse>();
        var warnings = new List<LevelWarning>();
        foreach (var need in plan.Needs.Where(n => cards.ContainsKey(n.MaterialId)))
        {
            var card = cards[need.MaterialId];
            var free = Math.Max(0, card.Available);
            var reservable = Math.Min(need.Required, free);
            requirements.Add(new RequirementResponse(
                card.Id, card.Code, card.Name, card.Unit, need.Required, card.Stock, free, reservable, need.Required - reservable, need.Parts));
            if (card.MinStock > 0 && free - reservable < card.MinStock)
            {
                warnings.Add(new LevelWarning(card.Id, card.Code, card.Name, free - reservable, card.MinStock));
            }
        }

        return new ConfigurationPreviewResponse(components, true, requirements, plan.Unchecked, warnings);
    }
}
