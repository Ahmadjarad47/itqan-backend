using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Requisitions.Common;

internal static class RequisitionView
{
    /// <summary>The response with card labels, and stock and a suggested place per line while the requisition is open.</summary>
    public static async Task<RequisitionResponse> BuildAsync(IApplicationDbContext db, Requisition r, DateOnly today, CancellationToken cancellationToken) =>
        (await BuildManyAsync(db, [r], today, cancellationToken))[0];

    /// <summary>The same response for several requisitions; the cards of all their lines are read in one query.</summary>
    public static async Task<IReadOnlyList<RequisitionResponse>> BuildManyAsync(
        IApplicationDbContext db, IReadOnlyCollection<Requisition> requisitions, DateOnly today, CancellationToken cancellationToken)
    {
        var ids = requisitions.SelectMany(r => r.Lines).Select(l => l.MaterialId).Distinct().ToList();
        var cards = await db.Materials.AsNoTracking().Include(m => m.Locations)
            .Where(m => ids.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, cancellationToken);

        return [.. requisitions.Select(r => Build(r, cards, today))];
    }

    private static RequisitionResponse Build(Requisition r, Dictionary<Guid, Material> cards, DateOnly today)
    {
        var lines = r.Lines.Select(line =>
        {
            var card = cards[line.MaterialId];
            var places = card.Locations.Where(l => l.Quantity > 0).OrderByDescending(l => l.Quantity).ToList();
            var place = !r.IsOpen
                ? null
                : places.Find(l => l.WarehouseId == r.WarehouseId && l.Quantity >= line.Quantity)
                  ?? places.Find(l => l.Quantity >= line.Quantity)
                  ?? places.FirstOrDefault();
            return new RequisitionLineResponse(
                line.Id,
                card.Id,
                card.Code,
                card.Name,
                card.Unit,
                line.Quantity,
                line.Note,
                card.Stock,
                place?.WarehouseId,
                place?.ShelfId,
                place is null ? 0 : Math.Min(line.Quantity, place.Quantity));
        });

        return new RequisitionResponse(
            r.Id, r.Number, r.Origin, r.DepartmentId, r.Requester, r.ProjectId, r.RequestDate, r.DueDate, r.WarehouseId, r.Status,
            r.IsOverdueOn(today), r.Notes, r.DeliveredAt, [.. lines], r.CreatedAt, r.Version);
    }
}
