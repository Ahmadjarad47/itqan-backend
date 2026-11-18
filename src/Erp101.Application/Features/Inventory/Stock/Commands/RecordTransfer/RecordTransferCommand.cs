using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Stock.Common;

namespace Erp101.Application.Features.Inventory.Stock.Commands.RecordTransfer;

/// <summary>S6: moves stock between two places as two movements sharing one transfer id; the cost does not change.</summary>
public sealed record RecordTransferCommand(
    Guid MaterialId,
    Guid FromWarehouseId,
    Guid? FromShelfId,
    Guid ToWarehouseId,
    Guid? ToShelfId,
    decimal Quantity,
    DateOnly Date,
    string Reference) : ICommand<StockPostedResponse>;
