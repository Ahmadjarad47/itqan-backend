namespace Erp101.Application.Features.Inventory.Reports.Queries.GetInventoryDashboard;

/// <summary>The movements of one warehouse (or of a subtree, once added up): how many came in and went out, and how much.</summary>
internal sealed record MovementTotals(Guid WarehouseId, int InCount, int OutCount, decimal InQuantity, decimal OutQuantity)
{
    public MovementTotals Plus(MovementTotals other) => this with
    {
        InCount = InCount + other.InCount,
        OutCount = OutCount + other.OutCount,
        InQuantity = InQuantity + other.InQuantity,
        OutQuantity = OutQuantity + other.OutQuantity,
    };
}
