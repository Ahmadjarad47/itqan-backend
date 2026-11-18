namespace Erp101.Domain.Inventory;

/// <summary>
/// One line of a card's history with running balances. <see cref="UnitPrice"/>: purchase price (in), selling price or
/// cost (out). <see cref="IssuedCost"/>: the cost charged to an outgoing quantity.
/// </summary>
public sealed record LedgerRow(
    StockMovement Movement,
    decimal? UnitPrice,
    decimal? Amount,
    decimal? IssuedCost,
    decimal BalanceQuantity,
    decimal AverageCost,
    decimal BalanceValue);
