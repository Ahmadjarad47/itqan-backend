using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Queries.GetProductionOrders;

/// <summary>One row of the orders list. <see cref="ShortageCount"/> is how many cards could not be fully held (C20).</summary>
public sealed record ProductionOrderListItem(
    Guid Id,
    string Number,
    Guid ProjectId,
    string ProjectCode,
    Guid ModelId,
    string ModelCode,
    int Quantity,
    string ContractRef,
    DateOnly ContractDate,
    ProductionOrderStatus Status,
    int ShortageCount,
    DateTimeOffset CreatedAt,
    uint Version);
