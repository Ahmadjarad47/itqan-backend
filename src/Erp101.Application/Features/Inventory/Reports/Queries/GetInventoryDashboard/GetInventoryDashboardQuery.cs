using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetInventoryDashboard;

/// <summary>The warehouse dashboard: totals, a summary per warehouse (T5) and the alerts (T6).</summary>
public sealed record GetInventoryDashboardQuery : IQuery<InventoryDashboardResponse>;
