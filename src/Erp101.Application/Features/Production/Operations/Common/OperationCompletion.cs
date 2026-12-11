using Erp101.Application.Abstractions.Data;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Application.Features.Inventory.ProductionOrders.Common;
using Microsoft.EntityFrameworkCore;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Common;

/// <summary>
/// Completing an operation (spec 04 R7, spec 05b P3–P5), shared by the operation's own endpoint and by completing its task (spec 07, T7).
/// Nothing is saved here.
/// </summary>
internal static class OperationCompletion
{
    /// <summary>
    /// Marks the operation completed or not. The first completion takes the consumables from stock (quantity per unit × lot size, from
    /// the fullest places first) as <c>consumption</c> movements, once in the operation's life. If one card is short the result fails (P4)
    /// and the caller must not save. Undoing the completion does not return them.
    /// </summary>
    /// <remarks><c>showAmounts</c>: the caller may see stock figures (inventory.view); otherwise a shortage names no numbers.</remarks>
    public static async Task<Result> SetCompletedAsync(
        IApplicationDbContext db, IDbLocks locks, RoutingOperation operation, decimal lotSize, bool completed, DateOnly? actualFinish, DateTimeOffset now,
        bool showAmounts, CancellationToken cancellationToken)
    {
        if (completed && actualFinish > StockDates.LatestToday(now))
        {
            return StockErrors.FutureDate; // it dates the consumption movements
        }

        operation.SetCompleted(completed, actualFinish, DateOnly.FromDateTime(now.UtcDateTime));
        if (!operation.Completed || operation.ConsumablesPosted || operation.Consumables.Count == 0)
        {
            return Result.Success();
        }

        var posted = await ConsumeAsync(db, locks, operation, lotSize, now, showAmounts, cancellationToken);
        if (posted.IsFailure)
        {
            return posted;
        }

        operation.MarkConsumablesPosted();
        return Result.Success();
    }

    private static async Task<Result> ConsumeAsync(
        IApplicationDbContext db, IDbLocks locks, RoutingOperation operation, decimal lotSize, DateTimeOffset now, bool showAmounts,
        CancellationToken cancellationToken)
    {
        var date = operation.ActualFinish ?? DateOnly.FromDateTime(now.UtcDateTime);
        var reference = $"عملية {operation.Sequence} - {operation.Name}";
        var projectId = await db.BomNodes.Where(n => n.Id == operation.NodeId).Select(n => (Guid?)n.ProjectId).SingleOrDefaultAsync(cancellationToken);
        await StockLoader.LockAllAsync(locks, operation.Consumables.Select(c => c.MaterialId), cancellationToken);
        foreach (var consumable in operation.Consumables)
        {
            var (material, history) = await StockLoader.LoadAsync(db, locks, consumable.MaterialId, cancellationToken);
            if (material is null)
            {
                return MaterialErrors.NotFound;
            }

            var needed = consumable.Quantity * lotSize;
            if (material.PlanDeduction(needed) is not { } legs)
            {
                return showAmounts ? StockErrors.InsufficientFor(material.Name, material.Stock, needed) : StockErrors.Shortage(material.Name);
            }

            var movements = legs
                .Select(leg => StockMovement.Consumption(material.Id, operation.Id, leg.WarehouseId, leg.ShelfId, leg.Quantity, date, now, reference))
                .ToList();
            // Spec 13, C24: consumables come first from the stock held for the same project's orders (oldest first).
            var held = await OrderConsumption.TakeAsync(db, material.Id, needed, orderId: null, projectId, cancellationToken);
            var posted = StockPosting.Post(material, history, movements, StockDates.LatestToday(now), held.Value);
            if (posted.IsFailure)
            {
                return showAmounts ? posted.Error : StockErrors.Shortage(material.Name);
            }

            material.AddReserved(-held.Value);

            db.StockMovements.AddRange(movements);
        }

        return Result.Success();
    }
}
