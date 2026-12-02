namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

/// <summary>C18: how much of one card a configuration needs, and which parts of the tree it is for.</summary>
internal sealed record Need(Guid MaterialId, decimal Required, IReadOnlyList<string> Parts);
