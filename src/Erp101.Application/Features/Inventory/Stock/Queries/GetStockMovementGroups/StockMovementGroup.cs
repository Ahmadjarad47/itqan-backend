using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovementGroups;

/// <summary>
/// One group. Only the fields of its grouping are filled: the card for "item", the date for "day", the type for "type",
/// and the document, source, supplier and latest date for "document" (a movement without a document is a group of one,
/// with <see cref="MovementId"/>). Value is quantity (either direction) times the movement's price, else the card's cost.
/// </summary>
public sealed record StockMovementGroup(
    Guid? MaterialId,
    string? MaterialCode,
    string? MaterialName,
    DateOnly? Date,
    StockMovementType? Type,
    string? DocumentNo,
    ReceiptSource? Source,
    Guid? SupplierId,
    Guid? MovementId,
    int Count,
    decimal InQuantity,
    decimal OutQuantity,
    decimal Value);
