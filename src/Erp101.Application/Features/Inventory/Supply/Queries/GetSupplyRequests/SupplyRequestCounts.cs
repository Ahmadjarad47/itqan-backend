namespace Erp101.Application.Features.Inventory.Supply.Queries.GetSupplyRequests;

/// <summary>
/// How many supply requests each tab holds, how many are not yet received, and the value of those that have a price
/// (unit price × quantity).
/// </summary>
public sealed record SupplyRequestCounts(
    int All,
    int Open,
    int Awaiting,
    int Late,
    int Rejected,
    int Received,
    int Pending,
    decimal PendingValue);
