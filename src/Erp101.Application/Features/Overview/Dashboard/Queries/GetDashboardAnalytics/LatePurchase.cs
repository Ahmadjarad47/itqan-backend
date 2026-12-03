namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboardAnalytics;

public sealed record LatePurchase(Guid Id, string Number, string Title, string? Supplier, DateOnly Eta, int DaysLate);
