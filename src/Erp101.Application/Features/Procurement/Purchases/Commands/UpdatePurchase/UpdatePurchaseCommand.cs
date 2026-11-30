using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.UpdatePurchase;

/// <summary>Title, quantity, unit, priority, destination warehouse and the ETAs. A received request is frozen (422 Purchase.Received).</summary>
public sealed record UpdatePurchaseCommand(
    Guid Id,
    string Title,
    decimal Quantity,
    UnitOfMeasure Unit,
    PurchasePriority Priority,
    Guid? WarehouseId,
    DateOnly? Eta,
    DateOnly? RevisedEta,
    uint ExpectedVersion,
    string? EtaRevisionReason = null) : ICommand<PurchaseResponse>;
