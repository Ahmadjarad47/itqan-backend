namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

/// <summary>One active version of a variable component in a preview; <see cref="Available"/> says it fits the chosen influencers (C10).</summary>
public sealed record ConfigurationVersionOption(Guid Id, string Code, int Number, string Description, bool Available);
