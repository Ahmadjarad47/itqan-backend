using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

/// <summary>One card of an order: what it needs, what is held, issued and given back (C19, C24, C26).</summary>
public sealed record ReservationResponse(
    Guid MaterialId,
    string Code,
    string Name,
    UnitOfMeasure Unit,
    decimal Required,
    decimal Reserved,
    decimal Consumed,
    decimal Released,
    decimal Hold,
    decimal Missing,
    decimal Stock,
    decimal Available);
