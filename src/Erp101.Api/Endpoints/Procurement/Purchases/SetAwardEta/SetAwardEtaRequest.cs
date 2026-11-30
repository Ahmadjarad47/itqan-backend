namespace Erp101.Api.Endpoints.Procurement.Purchases.SetAwardEta;

public sealed record SetAwardEtaRequest(DateOnly Eta, DateOnly? RevisedEta, string? Reason);
