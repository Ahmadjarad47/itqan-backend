using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetAwardArrival;

/// <summary>T19: when the goods of one award arrived. A null date clears it.</summary>
public sealed record SetAwardArrivalCommand(Guid Id, Guid AwardId, DateOnly? Date, string? Note, uint ExpectedVersion) : ICommand<PurchaseResponse>;
