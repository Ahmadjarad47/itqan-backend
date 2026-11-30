using Erp101.Domain.Bom;
using Erp101.Domain.Procurement;

namespace Erp101.Api.Endpoints.Procurement.Purchases.CreatePurchase;

public sealed record CreatePurchaseRequest(
    string? Title,
    decimal Quantity,
    UnitOfMeasure Unit,
    PurchasePriority Priority,
    Guid? MaterialId,
    Guid? WarehouseId,
    Guid? NodeId = null,
    string? Note = null);
