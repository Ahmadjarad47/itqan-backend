using Erp101.Domain.Procurement;

namespace Erp101.Api.Endpoints.Procurement.Purchases.SetAwardQuality;

public sealed record SetAwardQualityRequest(QualityResult? Result, DateOnly? Date, string? Note, string? CorrectiveAction);
