using Erp101.Application.Features.Inventory.Reports.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Supply.Queries.GetSupplySuggestions;

/// <summary>
/// <paramref name="SuggestedQuantity"/>: up to the card's maximum (up to its minimum when it has no maximum). A card that already has an
/// open supply request carries it in <paramref name="OpenRequestId"/> and <paramref name="OpenRequestNumber"/>.
/// </summary>
public sealed record SupplySuggestion(
    ReportItem Item,
    decimal Stock,
    decimal MinStock,
    decimal MaxStock,
    StockLevel Level,
    decimal SuggestedQuantity,
    Guid? OpenRequestId,
    string? OpenRequestNumber,
    decimal Reserved = 0,
    decimal Available = 0);
