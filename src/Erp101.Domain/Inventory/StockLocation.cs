using Erp101.Domain.Common;

namespace Erp101.Domain.Inventory;

/// <summary>
/// Quantity of a card on one shelf (or loose in a warehouse when <see cref="ShelfId"/> is null). Part of its
/// <see cref="Material"/>: changed only by stock movements, never directly.
/// </summary>
public sealed class StockLocation : Entity, IAuditExempt
{
    private StockLocation() { }

    internal StockLocation(Guid materialId, Guid warehouseId, Guid? shelfId)
    {
        MaterialId = materialId;
        WarehouseId = warehouseId;
        ShelfId = shelfId;
    }

    public Guid MaterialId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public Guid? ShelfId { get; private set; }

    public decimal Quantity { get; private set; }

    public bool Is(Guid warehouseId, Guid? shelfId) => WarehouseId == warehouseId && ShelfId == shelfId;

    internal void Add(decimal delta)
    {
        if (Quantity + delta < 0)
        {
            throw new InvalidOperationException("Stock on a location cannot go negative (S2).");
        }

        Quantity += delta;
    }
}
