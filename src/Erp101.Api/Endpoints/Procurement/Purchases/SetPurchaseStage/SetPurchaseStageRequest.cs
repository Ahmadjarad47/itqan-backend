namespace Erp101.Api.Endpoints.Procurement.Purchases.SetPurchaseStage;

public sealed record SetPurchaseStageRequest(bool Done, DateOnly? Date, DateOnly? StartDate, string? Note, bool Skip = false);
