using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Queries.GetProductionUnits;

/// <summary>One serial unit of the "products in production" tab (spec 13): where it came from and where it stands.</summary>
public sealed record ProductionUnitItem(
    Guid Id,
    string Serial,
    int Number,
    SerialUnitStatus Status,
    Guid ProjectId,
    string ProjectCode,
    Guid ModelId,
    string ModelCode,
    string ModelName,
    Guid? ProductionOrderId,
    string? OrderNumber);
