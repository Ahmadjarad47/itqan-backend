namespace Erp101.Application.Features.Inventory.Reports.Queries.GetInventoryDashboard;

/// <summary>How many alerts there are of each tone, over all of them: only the first of each kind are sent.</summary>
public sealed record AlertCounts(int Danger, int Warning, int Info);
