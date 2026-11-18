namespace Erp101.Domain.Inventory;

/// <summary>Q3: new → preparing → ready, one step back allowed; delivered only by issuing; cancelled from any open state.</summary>
public enum RequisitionStatus
{
    New = 0,
    Preparing = 1,
    Ready = 2,
    Delivered = 3,
    Cancelled = 4,
}
