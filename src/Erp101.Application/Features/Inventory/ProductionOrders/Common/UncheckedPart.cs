namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

/// <summary>C18: a bought or versioned part with no product card, so its stock is not checked.</summary>
public sealed record UncheckedPart(Guid NodeId, string Code, string Name);
