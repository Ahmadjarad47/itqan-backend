namespace Erp101.Application.Features.Inventory.Requisitions.Common;

/// <summary>One requested card, quantity and an optional note (e.g. "full sheets, uncut").</summary>
public sealed record RequisitionLineInput(Guid MaterialId, decimal Quantity, string? Note);
