namespace Erp101.Application.Features.Inventory.Reports.Queries.GetInventoryDashboard;

/// <summary>T5: one warehouse with its sub-warehouses: cards on hand, quantity and value, and movements in the last 30 days.</summary>
public sealed record WarehouseSummary(
    Guid Id,
    string Code,
    string Name,
    int Items,
    decimal Quantity,
    decimal Value,
    int InCount,
    int OutCount,
    decimal InQuantity,
    decimal OutQuantity);
