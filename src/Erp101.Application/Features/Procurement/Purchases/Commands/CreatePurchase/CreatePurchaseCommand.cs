using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.CreatePurchase;

/// <summary>
/// A standalone request, or a supply request when <paramref name="MaterialId"/> (the warehouse card to refill) is given. Component requests
/// are opened by the buy decision instead (R2). The number is PR-&lt;year&gt;-&lt;NNN&gt; from the server (R1).
/// </summary>
public sealed record CreatePurchaseCommand(
    string Title,
    decimal Quantity,
    UnitOfMeasure Unit,
    PurchasePriority Priority,
    Guid? MaterialId,
    Guid? WarehouseId) : ICommand<PurchaseResponse>;
