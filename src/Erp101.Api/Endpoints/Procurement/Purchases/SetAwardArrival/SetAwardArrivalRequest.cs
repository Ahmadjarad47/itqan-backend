namespace Erp101.Api.Endpoints.Procurement.Purchases.SetAwardArrival;

public sealed record SetAwardArrivalRequest(DateOnly? Date, string? Note);
