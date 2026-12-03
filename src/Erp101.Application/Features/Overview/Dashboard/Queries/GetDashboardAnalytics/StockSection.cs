namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboardAnalytics;

/// <summary>Taken from the inventory dashboard: cards, value on hand, and the cards empty or under their minimum.</summary>
public sealed record StockSection(int Materials, decimal Value, int Empty, int Low);
