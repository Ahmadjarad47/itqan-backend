namespace Erp101.Application.Features.Inventory.Reports.Queries.GetInventoryDashboard;

public sealed record InventoryDashboardResponse(
    DashboardTotals Totals, IReadOnlyList<WarehouseSummary> Warehouses, IReadOnlyList<InventoryAlert> Alerts, AlertCounts AlertCounts);
