using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetPurchaseAwards;

/// <summary>T12: the whole list of awards; quotes left out lose theirs.</summary>
public sealed record SetPurchaseAwardsCommand(Guid Id, IReadOnlyList<AwardLine> Awards, uint ExpectedVersion) : ICommand<PurchaseResponse>;
