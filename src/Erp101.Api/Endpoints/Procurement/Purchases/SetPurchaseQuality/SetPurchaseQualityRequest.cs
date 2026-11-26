using Erp101.Domain.Procurement;

namespace Erp101.Api.Endpoints.Procurement.Purchases.SetPurchaseQuality;

public sealed record SetPurchaseQualityRequest(QualityResult? Result, string? CorrectiveAction);
