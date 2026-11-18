namespace Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitions;

/// <summary>The outbound panel's chips: open requisitions by status, and how many are overdue.</summary>
public sealed record RequisitionCounts(int Open, int New, int Preparing, int Ready, int Overdue);
