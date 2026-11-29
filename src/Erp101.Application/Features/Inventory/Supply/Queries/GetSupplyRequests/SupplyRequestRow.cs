using Erp101.Domain.Bom;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Inventory.Supply.Queries.GetSupplyRequests;

/// <summary>One supply request with the names the table shows. <paramref name="StagesDone"/> holds one flag per stage, in order.</summary>
public sealed record SupplyRequestRow(
    Guid Id,
    string Number,
    string Title,
    Guid MaterialId,
    string? MaterialCode,
    string? MaterialName,
    Guid? WarehouseId,
    string? WarehouseName,
    decimal Quantity,
    UnitOfMeasure Unit,
    PurchasePriority Priority,
    Guid? SupplierId,
    string? SupplierName,
    decimal? UnitPrice,
    DateOnly? Eta,
    QualityResult? QualityResult,
    IReadOnlyList<bool> StagesDone,
    int EtaDelayDays,
    DateTimeOffset CreatedAt);
