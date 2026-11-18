namespace Erp101.Application.Features.Inventory.Reports.Queries.GetInventoryDashboard;

/// <summary>T6: one alert, pointing at a card or a requisition.</summary>
public sealed record InventoryAlert(AlertKind Kind, AlertTone Tone, string Title, string Text, Guid? MaterialId, Guid? RequisitionId);
