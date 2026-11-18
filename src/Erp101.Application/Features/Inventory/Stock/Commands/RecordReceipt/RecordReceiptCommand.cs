using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Stock.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Stock.Commands.RecordReceipt;

/// <summary>Incoming quantity at its purchase price (تسجيل الوارد); refreshes the card's unit cost.</summary>
public sealed record RecordReceiptCommand(
    Guid MaterialId,
    Guid WarehouseId,
    Guid? ShelfId,
    decimal Quantity,
    decimal UnitCost,
    DateOnly Date,
    ReceiptSource Source,
    string DocumentNo,
    string Reference,
    DateOnly? ExpiryDate) : ICommand<StockPostedResponse>;
