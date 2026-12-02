using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

/// <summary>
/// A production order with its reservations (spec 13). <see cref="Shortages"/> are the reservations that could not be filled (C20),
/// <see cref="Warnings"/> the cards that fell under their minimum (C21), <see cref="Unchecked"/> the parts with no card (C18, only on
/// create) and <see cref="Serials"/> the units a start made (C25, only on start). <see cref="Version"/> is sent as the ETag.
/// </summary>
public sealed record ProductionOrderResponse(
    Guid Id,
    string Number,
    Guid ProjectId,
    string ProjectCode,
    Guid ModelId,
    string ModelCode,
    string ModelName,
    int Quantity,
    string ContractRef,
    DateOnly ContractDate,
    ProductionOrderStatus Status,
    IReadOnlyList<ReservationResponse> Reservations,
    IReadOnlyList<ReservationResponse> Shortages,
    IReadOnlyList<LevelWarning> Warnings,
    IReadOnlyList<UncheckedPart> Unchecked,
    IReadOnlyList<string> Serials,
    DateTimeOffset CreatedAt,
    uint Version);
