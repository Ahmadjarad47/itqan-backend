namespace Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitions;

/// <summary>The order of the requisition board. Sent as kebab-case text.</summary>
public enum RequisitionSort
{
    /// <summary>Newest request first.</summary>
    Request = 0,

    /// <summary>Closest due date first.</summary>
    Due = 1,

    /// <summary>New, preparing, ready, delivered, cancelled; by due date inside each.</summary>
    Status = 2,

    /// <summary>Highest number first.</summary>
    Number = 3,
}
