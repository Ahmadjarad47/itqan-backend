namespace Erp101.Domain.Inventory;

public static class StockLevels
{
    /// <summary>A limit of 0 means none (as the front end's <c>stockLevel</c>).</summary>
    public static StockLevel Of(decimal stock, decimal min, decimal max) =>
        stock <= 0 && min > 0 ? StockLevel.Empty
        : min > 0 && stock < min ? StockLevel.Low
        : max > 0 && stock > max ? StockLevel.Over
        : StockLevel.Ok;
}
