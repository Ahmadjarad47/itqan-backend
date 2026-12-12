using Erp101.Application.Abstractions.Data;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

/// <summary>R9, T20: transferring an award to the warehouse brings its quantity into stock at its quote's price.</summary>
internal static class PurchaseReceiving
{
    private const string PurchasedCategoryCode = "PRC";

    /// <summary>
    /// A supply request refills its card; any other request goes to the purchased card carrying the component's code (created when
    /// missing). The movement is saved with the request. The component itself keeps no price: it costs whatever warehouse materials are
    /// assigned to it (B8), so assigning this card prices it at the card's cost.
    /// </summary>
    public static async Task<Result> ReceiveAsync(
        IApplicationDbContext db, IDbLocks locks, PurchaseRequest purchase, PurchaseAward award, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var warehouseId = purchase.WarehouseId!.Value; // the domain guarantees it
        if (!await locks.LockRowAsync<Warehouse>(warehouseId, RowLock.Share, cancellationToken))
        {
            return PurchaseErrors.WarehouseNotFound; // deleted since it was chosen
        }

        var price = purchase.PriceOf(award);
        var nodeCode = purchase.NodeId is { } nodeId
            ? await db.BomNodes.Where(n => n.Id == nodeId).Select(n => n.Code).SingleOrDefaultAsync(cancellationToken)
            : null;
        Material? material;
        IReadOnlyList<StockMovement> history;
        if (purchase.MaterialId is { } cardId)
        {
            (material, history) = await StockLoader.LoadAsync(db, locks, cardId, cancellationToken);
            if (material is null)
            {
                return PurchaseErrors.MaterialNotFound;
            }
        }
        else
        {
            var code = (nodeCode ?? purchase.Number).ToUpperInvariant();
            var found = await db.Materials.Where(m => m.Code == code).Select(m => new { m.Id, m.Kind }).SingleOrDefaultAsync(cancellationToken);
            if (found is not null && found.Kind != MaterialKind.Purchased)
            {
                return PurchaseErrors.CardCodeTaken;
            }

            if (found is not null)
            {
                (material, history) = await StockLoader.LoadAsync(db, locks, found.Id, cancellationToken);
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
                    price);
                material.DesignateLocation(warehouseId, null);
                db.Materials.Add(material);
                history = [];
            }
        }

        var shelfId = material!.Locations.FirstOrDefault(l => l.WarehouseId == warehouseId)?.ShelfId;
        var receipt = StockMovement.Receipt(
            material.Id, warehouseId, shelfId, award.Quantity, price, award.ReceivedOn!.Value, now, ReceiptSource.Supply,
            purchase.Number, string.Empty, null, award.SupplierId, purchase.Id);
        var posted = StockPosting.Post(material, history, [receipt], StockDates.LatestToday(now));
        if (posted.IsFailure)
        {
            return posted.Error;
        }

        db.StockMovements.Add(receipt);
        return Result.Success();
    }
}
