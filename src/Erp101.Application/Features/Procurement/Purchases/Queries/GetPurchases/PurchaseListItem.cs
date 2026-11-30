using Erp101.Domain.Bom;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchases;

/// <summary>One row of the purchase list; see <c>PurchaseResponse</c> for the meaning of the computed values.</summary>
public sealed record PurchaseListItem(
    Guid Id,
    string Number,
    string Title,
    PurchaseKind Kind,
    Guid? ProjectId,
    string? ProjectCode,
    Guid? NodeId,
    Guid? MaterialId,
    Guid? WarehouseId,
    decimal Quantity,
    UnitOfMeasure Unit,
    PurchasePriority Priority,
    Guid? SupplierId,
    string? SupplierName,
    decimal? UnitPrice,
    DateOnly? Eta,
    PurchaseStageKey? CurrentStage,
    int DoneStages,
    decimal Progress,
    string Status,
    bool Completed,
    bool Delayed,
    int EtaDelayDays,
    int OverdueContacts,
    DateTimeOffset CreatedAt,
    string? NodeCode,
    IReadOnlyList<bool> StagesDone,
    int? ResearchDays,
    QualityResult? QualityResult,
    int Awards);
