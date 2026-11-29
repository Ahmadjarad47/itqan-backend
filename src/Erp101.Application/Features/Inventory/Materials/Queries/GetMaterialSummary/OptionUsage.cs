namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialSummary;

/// <summary>How many cards have this catalog option as their category or nature.</summary>
public sealed record OptionUsage(Guid OptionId, int Cards);
