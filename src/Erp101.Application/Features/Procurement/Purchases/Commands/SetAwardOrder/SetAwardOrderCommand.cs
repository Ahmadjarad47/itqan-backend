using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetAwardOrder;

/// <summary>T15: the purchase order of one award. The first save gives its PO number.</summary>
public sealed record SetAwardOrderCommand(Guid Id, Guid AwardId, DateOnly Date, string? Note, uint ExpectedVersion) : ICommand<PurchaseResponse>;
