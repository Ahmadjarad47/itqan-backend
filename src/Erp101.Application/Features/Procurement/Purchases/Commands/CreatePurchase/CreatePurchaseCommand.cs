using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.CreatePurchase;

/// <summary>
/// A standalone request, or a supply request when <paramref name="MaterialId"/> (the warehouse card to refill) is given. With <paramref name="NodeId"/> it is the request of a component
/// decided buy, and the title, quantity and unit come from the tree (T1–T3). The number is PR-&lt;year&gt;-&lt;NNN&gt; from the server (R1).
/// </summary>
public sealed record CreatePurchaseCommand(
    string Title,
    decimal Quantity,
    UnitOfMeasure Unit,
    PurchasePriority Priority,
    Guid? MaterialId,
    Guid? WarehouseId,
    Guid? NodeId = null,
    string? Note = null) : ICommand<PurchaseResponse>;
