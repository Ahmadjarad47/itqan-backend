using Erp101.Domain.Common;

namespace Erp101.Domain.Inventory;

/// <summary>
/// One line of the stock history. Never changed or deleted (S7): corrections are new movements. Quantity is signed:
/// positive in, negative out. A transfer is two movements sharing <see cref="TransferId"/> (S6).
/// </summary>
public sealed class StockMovement : AuditableEntity
{
    public const int DocumentMaxLength = 60;
    public const int ReferenceMaxLength = 300;

    private StockMovement() { }

    private StockMovement(Guid materialId, StockMovementType type, decimal quantity, DateOnly date, DateTimeOffset at, Guid warehouseId, Guid? shelfId)
    {
        MaterialId = materialId;
        Type = type;
        Quantity = quantity;
        Date = date;
        At = at;
        WarehouseId = warehouseId;
        ShelfId = shelfId;
    }

    public Guid MaterialId { get; private set; }

    public StockMovementType Type { get; private set; }

    /// <summary>Signed: positive for incoming, negative for outgoing.</summary>
    public decimal Quantity { get; private set; }

    /// <summary>Business date of the operation.</summary>
    public DateOnly Date { get; private set; }

    /// <summary>When it was recorded; orders movements of the same date.</summary>
    public DateTimeOffset At { get; private set; }

    public Guid WarehouseId { get; private set; }

    public Guid? ShelfId { get; private set; }

    /// <summary>Purchase price for incoming movements; the cost actually charged per unit for outgoing ones (S4).</summary>
    public decimal? UnitCost { get; private set; }

    /// <summary>Optional selling price per unit on issues.</summary>
    public decimal? SellPrice { get; private set; }

    public ReceiptSource? Source { get; private set; }

    /// <summary>Invoice or requisition number.</summary>
    public string DocumentNo { get; private set; } = string.Empty;

    public string Reference { get; private set; } = string.Empty;

    /// <summary>Expiry of the received batch.</summary>
    public DateOnly? ExpiryDate { get; private set; }

    public Guid? TransferId { get; private set; }

    public bool IsOutgoing => Quantity < 0;

    public static StockMovement Receipt(
        Guid materialId, Guid warehouseId, Guid? shelfId, decimal quantity, decimal unitCost, DateOnly date, DateTimeOffset at,
        ReceiptSource source, string documentNo, string reference, DateOnly? expiryDate)
    {
        Positive(quantity);
        return new StockMovement(materialId, StockMovementType.Receipt, quantity, date, at, warehouseId, shelfId)
        {
            UnitCost = unitCost < 0 ? throw new ArgumentOutOfRangeException(nameof(unitCost)) : unitCost,
            Source = source,
            DocumentNo = documentNo.Trim(),
            Reference = string.IsNullOrWhiteSpace(reference) ? documentNo.Trim() : reference.Trim(),
            ExpiryDate = expiryDate,
        };
    }

    /// <summary>An issue or a write-off from one location; its cost is set when posted (S4).</summary>
    public static StockMovement Outgoing(
        Guid materialId, StockMovementType type, Guid warehouseId, Guid? shelfId, decimal quantity, DateOnly date, DateTimeOffset at,
        string documentNo, string reference, decimal? sellPrice)
    {
        if (type is not (StockMovementType.Issue or StockMovementType.Writeoff))
        {
            throw new ArgumentOutOfRangeException(nameof(type), "Outgoing movements are issues or write-offs.");
        }

        Positive(quantity);
        return new StockMovement(materialId, type, -quantity, date, at, warehouseId, shelfId)
        {
            DocumentNo = documentNo.Trim(),
            Reference = reference.Trim(),
            SellPrice = sellPrice,
        };
    }

    /// <summary>S6: one leg of a transfer, out (negative) or in (positive).</summary>
    public static StockMovement TransferLeg(
        Guid materialId, Guid transferId, Guid warehouseId, Guid? shelfId, decimal signedQuantity, DateOnly date, DateTimeOffset at, string reference) =>
        new(materialId, StockMovementType.Transfer, signedQuantity, date, at, warehouseId, shelfId)
        {
            TransferId = transferId,
            Reference = reference.Trim(),
        };

    /// <summary>S5: the difference between the counted and the recorded quantity; an increase is valued at the current cost.</summary>
    public static StockMovement Adjustment(
        Guid materialId, Guid warehouseId, Guid? shelfId, decimal difference, decimal currentUnitCost, DateOnly date, DateTimeOffset at, string reference) =>
        new(materialId, StockMovementType.Adjustment, difference, date, at, warehouseId, shelfId)
        {
            UnitCost = difference > 0 ? currentUnitCost : null,
            Reference = reference.Trim(),
        };

    /// <summary>S4: the cost charged per unit, kept so later price changes don't rewrite history.</summary>
    internal void ChargeCost(decimal unitCost) => UnitCost = Math.Round(unitCost, 4);

    private static void Positive(decimal quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero (S1).");
        }
    }
}
