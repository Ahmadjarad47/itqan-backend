using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Stock.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Stock.Commands.RecordIssue;

/// <summary>
/// An issue or a write-off. With a warehouse it comes from that place; without one it is taken from the fullest places
/// first, one movement per place (S2). Never more than what is there. <paramref name="ProductionOrderId"/> (spec 13, C24) makes it
/// the order's consumption: it may take the stock held for that order; any other issue cannot take held stock (C23).
/// </summary>
public sealed record RecordIssueCommand(
    Guid MaterialId,
    StockMovementType Type,
    Guid? WarehouseId,
    Guid? ShelfId,
    decimal Quantity,
    DateOnly Date,
    string Reference,
    string DocumentNo,
    decimal? SellPrice,
    Guid? ProductionOrderId = null) : ICommand<StockPostedResponse>;
