namespace Erp101.Domain.Inventory;

/// <summary>Where a requisition was raised: in the system, or copied from a paper form.</summary>
public enum RequisitionOrigin
{
    System = 0,
    Paper = 1,
}
