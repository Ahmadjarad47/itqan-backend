using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

/// <summary>What a configuration needs of one product card (C18), against the free stock now (C19). <see cref="Missing"/> is the shortage (C20).</summary>
public sealed record RequirementResponse(
    Guid MaterialId,
    string Code,
    string Name,
    UnitOfMeasure Unit,
    decimal Required,
    decimal Stock,
    decimal Available,
    decimal Reservable,
    decimal Missing,
    IReadOnlyList<string> Parts);
