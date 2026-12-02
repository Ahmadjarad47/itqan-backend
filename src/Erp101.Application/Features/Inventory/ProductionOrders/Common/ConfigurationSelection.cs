namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

/// <summary>Spec 13: the version chosen for one variable component. Partial lists are fine for a preview; an order needs all of them.</summary>
public sealed record ConfigurationSelection(Guid NodeId, Guid VersionId);
