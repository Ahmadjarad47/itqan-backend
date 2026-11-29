namespace Erp101.Application.Features.Inventory.Warehouses.Queries.GetShelfUsage;

/// <summary>How many cards have a balance on a shelf, and their quantity. A shelf no card is placed on is not listed.</summary>
public sealed record ShelfUsage(Guid ShelfId, int Items, decimal Quantity);
