using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetPurchaseMcdm;

/// <summary>
/// R8: replaces the decision matrix. Weights above zero (normalised), scores 0 to 10 integers: <c>scores[quoteId][criterionId]</c>.
/// </summary>
public sealed record SetPurchaseMcdmCommand(
    Guid Id,
    IReadOnlyList<McdmCriterion> Criteria,
    IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, int>> Scores,
    uint ExpectedVersion) : ICommand<PurchaseResponse>;
