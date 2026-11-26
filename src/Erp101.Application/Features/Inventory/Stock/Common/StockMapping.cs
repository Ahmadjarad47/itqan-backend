using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Stock.Common;

internal static class StockMapping
{
    public static StockMovementResponse ToResponse(this StockMovement m) => new(
        m.Id,
        m.MaterialId,
        m.Type,
        m.Quantity,
        m.Date,
        m.At,
        m.WarehouseId,
        m.ShelfId,
        m.UnitCost,
        m.SellPrice,
        m.Source,
        m.DocumentNo,
        m.Reference,
        m.ExpiryDate,
        m.TransferId,
        m.RequisitionId,
        m.OperationId,
        m.SupplierId,
        m.PurchaseId);

    public static StockPostedResponse Posted(this Material material, IEnumerable<StockMovement> movements) =>
        new(material.Id, material.Stock, material.UnitCost, [.. movements.Select(m => m.ToResponse())]);
}
