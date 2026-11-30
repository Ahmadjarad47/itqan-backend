using Erp101.Domain.Procurement;

namespace Erp101.Api.Endpoints.Procurement.Purchases.SetPurchaseAwards;

public sealed record SetPurchaseAwardsRequest(IReadOnlyList<AwardLine>? Awards);
