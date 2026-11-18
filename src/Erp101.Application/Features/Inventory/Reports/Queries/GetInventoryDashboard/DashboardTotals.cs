namespace Erp101.Application.Features.Inventory.Reports.Queries.GetInventoryDashboard;

/// <summary>The dashboard's headline figures. <see cref="ExpiringLots"/> counts lots expiring within 30 days or expired.</summary>
public sealed record DashboardTotals(
    int Materials,
    decimal StockValue,
    int Empty,
    int Low,
    int Over,
    int ExpiringLots,
    int OpenRequisitions,
    int OverdueRequisitions);
