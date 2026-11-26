using Erp101.Domain.Procurement;

namespace Erp101.Api.Endpoints.Procurement.Purchases.SetPurchaseMcdm;

public sealed record SetPurchaseMcdmRequest(
    IReadOnlyList<McdmCriterion>? Criteria,
    IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, int>>? Scores);
