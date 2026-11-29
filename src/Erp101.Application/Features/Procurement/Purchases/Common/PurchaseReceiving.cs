using Erp101.Application.Abstractions.Data;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

/// <summary>R9: completing the warehouse receipt brings the quantity into stock at the chosen price.</summary>
internal static class PurchaseReceiving
{
    private const string PurchasedCategoryCode = "PRC";

    /// <summary>
    /// A supply request refills its card; any other request goes to the purchased card carrying the component's code (created when
    /// missing). The movement is saved with the request, and a component's purchase price takes the chosen price.
    /// </summary>
    public static async Task<Result> ReceiveAsync(
        IApplicationDbContext db, IDbLocks locks, PurchaseRequest purchase, DateOnly today, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var warehouseId = purchase.WarehouseId!.Value; // R4 guarantees it
        if (!await locks.LockRowAsync<Warehouse>(warehouseId, RowLock.Share, cancellationToken))
        {
            return PurchaseErrors.WarehouseNotFound; // deleted since it was chosen
        }

        var node = purchase.NodeId is { } nodeId ? await db.BomNodes.SingleOrDefaultAsync(n => n.Id == nodeId, cancellationToken) : null;
        Material? material;
        IReadOnlyList<StockMovement> history;
        if (purchase.MaterialId is { } cardId)
        {
            (material, history) = await StockLoader.LoadAsync(db, cardId, cancellationToken);
            if (material is null)
            {
                return PurchaseErrors.MaterialNotFound;
            }
        }
        else
        {
            var code = (node?.Code ?? purchase.Number).ToUpperInvariant();
            var found = await db.Materials.Where(m => m.Code == code).Select(m => new { m.Id, m.Kind }).SingleOrDefaultAsync(cancellationToken);
            if (found is not null && found.Kind != MaterialKind.Purchased)
            {
                return PurchaseErrors.CardCodeTaken;
            }

            if (found is not null)
            {
                (material, history) = await StockLoader.LoadAsync(db, found.Id, cancellationToken);
            }
            else
            {
                var category = await db.CatalogOptions
                    .Where(o => o.List == CatalogList.Category && o.Code == PurchasedCategoryCode)
                    .Select(o => (Guid?)o.Id)
                    .FirstOrDefaultAsync(cancellationToken);
                material = Material.Create(
                    new MaterialCard(
                        code, purchase.Title, MaterialKind.Purchased, purchase.Unit, 0, 0, category, null, CostMethod.Average, MarginType.Percent, 0, string.Empty),
                    purchase.UnitPrice ?? 0);
                material.DesignateLocation(warehouseId, null);
                db.Materials.Add(material);
                history = [];
            }
        }

        var shelfId = material!.Locations.FirstOrDefault(l => l.WarehouseId == warehouseId)?.ShelfId;
        var receipt = StockMovement.Receipt(
            material.Id, warehouseId, shelfId, purchase.Quantity, purchase.UnitPrice ?? material.UnitCost, today, now, ReceiptSource.Supply,
            purchase.Number, string.Empty, null, purchase.SupplierId, purchase.Id);
        var posted = StockPosting.Post(material, history, [receipt], StockDates.LatestToday(now));
        if (posted.IsFailure)
        {
            return posted.Error;
        }

        db.StockMovements.Add(receipt);
        if (node is not null && purchase.UnitPrice is { } price)
        {
            node.Decide(node.Decision, price);
        }

        return Result.Success();
    }
}
