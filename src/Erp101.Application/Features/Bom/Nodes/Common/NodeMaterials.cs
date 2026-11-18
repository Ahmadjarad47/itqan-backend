using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Bom;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Nodes.Common;

internal static class NodeMaterials
{
    /// <summary>The node's materials with their card code, name and unit, ordered by code.</summary>
    public static async Task<IReadOnlyList<NodeMaterialResponse>> LoadAsync(IApplicationDbContext db, BomNode node, CancellationToken cancellationToken)
    {
        if (node.Materials.Count == 0)
        {
            return [];
        }

        var ids = node.Materials.Select(m => m.MaterialId).ToList();
        var cards = await db.Materials.AsNoTracking()
            .Where(m => ids.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => (m.Code, m.Name, m.Unit), cancellationToken);
        return
        [
            .. node.Materials
                .Where(m => cards.ContainsKey(m.MaterialId))
                .Select(m => new NodeMaterialResponse(m.MaterialId, cards[m.MaterialId].Code, cards[m.MaterialId].Name, cards[m.MaterialId].Unit, m.Quantity))
                .OrderBy(m => m.Code, CodeComparer.Instance),
        ];
    }
}
