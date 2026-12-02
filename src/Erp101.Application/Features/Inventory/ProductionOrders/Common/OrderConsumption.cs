using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

/// <summary>
/// Spec 13, C24: issues that belong to a production order count as its consumption and may take the stock held for it. The caller posts
/// the stock movement with the returned quantity as <c>fromReserved</c>, and only then calls <see cref="Material.AddReserved"/> with its negative.
/// </summary>
internal static class OrderConsumption
{
    /// <summary>
    /// For an explicit order: the whole <paramref name="quantity"/> is its consumption. For a project (a requisition, an operation's consumables):
    /// the oldest active orders of the project that hold this card are consumed first, up to what they hold; the rest comes from free stock.
    /// Returns how much of the quantity came out of the holds. Nothing is saved.
    /// </summary>
    public static async Task<Result<decimal>> TakeAsync(
        IApplicationDbContext db, Guid materialId, decimal quantity, Guid? orderId, Guid? projectId, CancellationToken cancellationToken)
    {
        if (orderId is { } explicitId)
        {
            var order = await db.ProductionOrders.Include(o => o.Reservations).SingleOrDefaultAsync(o => o.Id == explicitId, cancellationToken);
            return order is null ? ProductionOrderErrors.NotFound : order.Consume(materialId, quantity);
        }

        if (projectId is not { } project)
        {
            return 0m;
        }

        var orders = await db.ProductionOrders.Include(o => o.Reservations)
            .Where(o => o.ProjectId == project && o.Status != ProductionOrderStatus.Cancelled && o.Reservations.Any(r => r.MaterialId == materialId))
            .OrderBy(o => o.CreatedAt)
            .ToListAsync(cancellationToken);
        var remaining = quantity;
        var fromHold = 0m;
        foreach (var order in orders.TakeWhile(_ => remaining > 0))
        {
            var hold = order.Reservations.Single(r => r.MaterialId == materialId).Hold;
            var taken = Math.Min(remaining, hold);
            if (taken <= 0)
            {
                continue;
            }

            var consumed = order.Consume(materialId, taken);
            fromHold += consumed.Value;
            remaining -= taken;
        }

        return fromHold;
    }
}
