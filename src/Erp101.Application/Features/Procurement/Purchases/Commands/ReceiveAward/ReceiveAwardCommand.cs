using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.ReceiveAward;

/// <summary>T20: transfers one award into the request's warehouse. A null date means today.</summary>
public sealed record ReceiveAwardCommand(Guid Id, Guid AwardId, DateOnly? Date, uint ExpectedVersion) : ICommand<PurchaseResponse>;
