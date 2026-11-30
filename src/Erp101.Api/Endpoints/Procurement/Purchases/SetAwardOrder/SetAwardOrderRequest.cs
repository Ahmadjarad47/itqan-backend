namespace Erp101.Api.Endpoints.Procurement.Purchases.SetAwardOrder;

public sealed record SetAwardOrderRequest(DateOnly Date, string? Note);
