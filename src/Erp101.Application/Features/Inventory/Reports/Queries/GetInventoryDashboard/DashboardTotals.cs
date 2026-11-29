namespace Erp101.Application.Features.Inventory.Reports.Queries.GetInventoryDashboard;

/// <summary>
/// The dashboard's headline figures. <see cref="ExpiringLots"/> counts lots expiring within 30 days or expired,
/// <see cref="InStock"/> the cards with a balance, and <see cref="AwaitingReceipt"/> the supply requests that passed quality
/// control and are not received yet.
/// </summary>
public sealed record DashboardTotals(
    int Materials,
    decimal StockValue,
    int Empty,
    int Low,
    int Over,
    int ExpiringLots,
    int OpenRequisitions,
    int OverdueRequisitions,
    int InStock,
    int AwaitingReceipt);
