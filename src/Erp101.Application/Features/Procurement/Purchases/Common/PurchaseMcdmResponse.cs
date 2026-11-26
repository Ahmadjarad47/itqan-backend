using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

/// <summary>The matrix as stored (<c>scores[quoteId][criterionId]</c>, 0 to 10) and the computed score and rank of every quote.</summary>
public sealed record PurchaseMcdmResponse(
    IReadOnlyList<McdmCriterion> Criteria,
    IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, int>> Scores,
    IReadOnlyList<McdmScore> Results);
