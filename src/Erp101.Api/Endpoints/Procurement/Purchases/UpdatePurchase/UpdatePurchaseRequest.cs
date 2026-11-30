using Erp101.Domain.Bom;
using Erp101.Domain.Procurement;

namespace Erp101.Api.Endpoints.Procurement.Purchases.UpdatePurchase;

public sealed record UpdatePurchaseRequest(
    string? Title,
    decimal Quantity,
    UnitOfMeasure Unit,
    PurchasePriority Priority,
    Guid? WarehouseId,
    DateOnly? Eta,
    DateOnly? RevisedEta,
    string? EtaRevisionReason = null);
