using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetAwardEta;

/// <summary>T17: the planned and revised arrival dates of one award. Changing the revised date needs a reason.</summary>
public sealed record SetAwardEtaCommand(Guid Id, Guid AwardId, DateOnly Eta, DateOnly? RevisedEta, string? Reason, uint ExpectedVersion) : ICommand<PurchaseResponse>;
