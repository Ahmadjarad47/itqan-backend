namespace Erp101.Application.Features.Inventory.Reports.Queries.GetInventoryDashboard;

/// <summary>What an alert is about. Sent as kebab-case text (stock-empty, requisition-overdue…).</summary>
public enum AlertKind
{
    StockEmpty = 0,
    StockLow = 1,
    StockOver = 2,
    Expired = 3,
    Expiring = 4,
    RequisitionOverdue = 5,
}
