using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Stock.Common;

namespace Erp101.Application.Features.Inventory.Stock.Commands.RecordAdjustment;

/// <summary>S5: a stock count. The difference from the recorded quantity at that place is recorded as one movement.</summary>
public sealed record RecordAdjustmentCommand(
    Guid MaterialId,
    Guid WarehouseId,
    Guid? ShelfId,
    decimal CountedQuantity,
    DateOnly Date,
    string Reference) : ICommand<StockPostedResponse>;
