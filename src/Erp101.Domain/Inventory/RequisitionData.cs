namespace Erp101.Domain.Inventory;

/// <summary>The editable part of a requisition: who asks, for what project, by when, from which warehouse, and the lines.</summary>
public sealed record RequisitionData(
    Guid? DepartmentId,
    string Requester,
    Guid? ProjectId,
    DateOnly RequestDate,
    DateOnly DueDate,
    Guid? WarehouseId,
    string Notes,
    IReadOnlyList<(Guid MaterialId, decimal Quantity, string Note)> Lines);
