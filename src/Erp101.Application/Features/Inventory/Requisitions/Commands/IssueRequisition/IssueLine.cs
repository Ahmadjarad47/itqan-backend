namespace Erp101.Application.Features.Inventory.Requisitions.Commands.IssueRequisition;

/// <summary>What is issued for one line: from which place, how much (0 to the requested quantity), and an optional selling price.</summary>
public sealed record IssueLine(Guid LineId, Guid WarehouseId, Guid? ShelfId, decimal Quantity, decimal? SellPrice);
