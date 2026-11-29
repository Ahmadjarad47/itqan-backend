namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialSummary;

/// <summary>
/// <see cref="BelowMinimum"/> counts cards with a minimum whose stock is under it (the empty ones included),
/// <see cref="ZeroStock"/> every card with nothing in stock. <see cref="OptionUsage"/> is how many cards use each category or nature.
/// </summary>
public sealed record MaterialSummaryResponse(
    int Cards,
    decimal StockValue,
    int BelowMinimum,
    int AboveMaximum,
    int ZeroStock,
    IReadOnlyList<OptionUsage> OptionUsage);
