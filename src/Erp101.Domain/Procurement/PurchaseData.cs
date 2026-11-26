using Erp101.Domain.Bom;

namespace Erp101.Domain.Procurement;

/// <summary>The editable part of a purchase request.</summary>
public sealed record PurchaseData(
    string Title,
    decimal Quantity,
    UnitOfMeasure Unit,
    PurchasePriority Priority,
    Guid? WarehouseId,
    DateOnly? Eta,
    DateOnly? RevisedEta);
