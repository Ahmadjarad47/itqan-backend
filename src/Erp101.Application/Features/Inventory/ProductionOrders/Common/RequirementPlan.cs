namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

internal sealed record RequirementPlan(IReadOnlyList<Need> Needs, IReadOnlyList<UncheckedPart> Unchecked);
