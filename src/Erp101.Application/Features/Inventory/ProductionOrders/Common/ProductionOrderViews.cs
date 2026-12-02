using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

/// <summary>Reads an order with the names and the stock of its cards (spec 13).</summary>
internal static class ProductionOrderViews
{
    /// <summary>The order, tracked when <paramref name="forChange"/> is true, with its reservations.</summary>
    public static async Task<ProductionOrder?> LoadAsync(IApplicationDbContext db, Guid id, bool forChange, CancellationToken cancellationToken)
    {
        var orders = db.ProductionOrders.Include(o => o.Reservations);
        return forChange
            ? await orders.SingleOrDefaultAsync(o => o.Id == id, cancellationToken)
            : await orders.AsNoTracking().SingleOrDefaultAsync(o => o.Id == id, cancellationToken);
    }

    public static async Task<ProductionOrderResponse> ToResponseAsync(
        IApplicationDbContext db,
        ProductionOrder order,
        IReadOnlyList<UncheckedPart>? unchecked_,
        IReadOnlyList<string>? serials,
        CancellationToken cancellationToken)
    {
        var ids = order.Reservations.Select(r => r.MaterialId).ToList();
        var cards = await db.Materials.AsNoTracking().Include(m => m.Locations).Where(m => ids.Contains(m.Id)).ToDictionaryAsync(m => m.Id, cancellationToken);
        var project = await db.Projects.AsNoTracking().Where(p => p.Id == order.ProjectId).Select(p => p.Code).SingleAsync(cancellationToken);
        var model = await db.ProjectModels.AsNoTracking().Where(m => m.Id == order.ModelId).Select(m => new { m.Code, m.Name }).SingleAsync(cancellationToken);

        var reservations = order.Reservations
            .Where(r => cards.ContainsKey(r.MaterialId))
            .Select(r =>
            {
                var card = cards[r.MaterialId];
                return new ReservationResponse(
                    card.Id, card.Code, card.Name, card.Unit, r.Required, r.Reserved, r.Consumed, r.Released, r.Hold, r.Missing, card.Stock, card.Available);
            })
            .OrderBy(r => r.Code, StringComparer.Ordinal)
            .ToList();

        var warnings = order.IsActive
            ? reservations
                .Where(r => cards[r.MaterialId].MinStock > 0 && cards[r.MaterialId].Available < cards[r.MaterialId].MinStock)
                .Select(r => new LevelWarning(r.MaterialId, r.Code, r.Name, cards[r.MaterialId].Available, cards[r.MaterialId].MinStock))
                .ToList()
            : [];

        return new ProductionOrderResponse(
            order.Id,
            order.Number,
            order.ProjectId,
            project,
            order.ModelId,
            model.Code,
            model.Name,
            order.Quantity,
            order.ContractRef,
            order.ContractDate,
            order.Status,
            reservations,
            [.. reservations.Where(r => r.Missing > 0)],
            warnings,
            unchecked_ ?? [],
            serials ?? [],
            order.CreatedAt,
            order.Version);
    }
}
