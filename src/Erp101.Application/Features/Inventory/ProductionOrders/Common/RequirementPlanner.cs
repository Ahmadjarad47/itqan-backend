using Erp101.Application.Abstractions.Data;
using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Domain.Bom;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

/// <summary>
/// Spec 13, C18: which product cards a configuration needs, and how many. A part is checked when it has a chosen version (its card, if the
/// version names one) or is decided as bought (the card with its code). A part with a card is taken as a whole: its children are not
/// counted. Parts that should have a card and have none are listed as unchecked.
/// </summary>
internal static class RequirementPlanner
{
    public static async Task<RequirementPlan> PlanAsync(
        IApplicationDbContext db,
        ProjectVersioning versioning,
        IReadOnlyDictionary<Guid, Guid> selections,
        int quantity,
        CancellationToken cancellationToken)
    {
        var tree = new BomTree(versioning.Nodes.Values);
        var codes = tree.Nodes.Where(n => n.Decision == SourcingDecision.Buy).Select(n => n.Code.ToUpperInvariant()).ToList();
        var cardsByCode = (await db.Materials.AsNoTracking()
                .Where(m => codes.Contains(m.Code))
                .Select(m => new { m.Id, m.Code })
                .ToListAsync(cancellationToken))
            .ToDictionary(m => m.Code, m => m.Id, StringComparer.OrdinalIgnoreCase);

        var skipped = new HashSet<Guid>();
        var required = new Dictionary<Guid, (decimal Quantity, List<string> Parts)>();
        var unchecked_ = new List<UncheckedPart>();
        foreach (var (node, _) in tree.Flatten())
        {
            if (skipped.Contains(node.Id))
            {
                continue;
            }

            Guid? card = null;
            var checkPart = false;
            if (selections.TryGetValue(node.Id, out var versionId) && versioning.Version(versionId) is { } version)
            {
                checkPart = true;
                card = version.MaterialId;
            }

            if (card is null && node.Decision == SourcingDecision.Buy)
            {
                checkPart = true;
                card = cardsByCode.TryGetValue(node.Code, out var byCode) ? byCode : null;
            }

            if (!checkPart)
            {
                continue;
            }

            if (card is not { } cardId)
            {
                unchecked_.Add(new UncheckedPart(node.Id, node.Code, node.Name));
                continue;
            }

            foreach (var descendant in tree.Descendants(node.Id))
            {
                skipped.Add(descendant.Id);
            }

            var amount = tree.QuantityPerEndProduct(node.Id) * quantity;
            if (required.TryGetValue(cardId, out var known))
            {
                known.Parts.Add(node.Code);
                required[cardId] = (known.Quantity + amount, known.Parts);
            }
            else
            {
                required[cardId] = (amount, [node.Code]);
            }
        }

        return new RequirementPlan([.. required.Select(r => new Need(r.Key, r.Value.Quantity, r.Value.Parts))], unchecked_);
    }
}
