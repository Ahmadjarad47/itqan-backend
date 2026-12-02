using System.Text.Json;
using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Materials.Common;

/// <summary>
/// A product card with its stock per place. <see cref="UnitCost"/> follows the card's method; <see cref="SellingPrice"/>
/// adds the margin; <see cref="StockValue"/> is stock × unit cost. <see cref="Reserved"/> is held for production orders and
/// <see cref="Available"/> = stock − reserved (spec 13, C19). <see cref="Version"/> is sent as the ETag.
/// </summary>
public sealed record MaterialResponse(
    Guid Id,
    string Code,
    string Name,
    MaterialKind Kind,
    UnitOfMeasure Unit,
    decimal MinStock,
    decimal MaxStock,
    Guid? CategoryId,
    Guid? NatureId,
    CostMethod CostMethod,
    MarginType MarginType,
    decimal MarginValue,
    string Notes,
    decimal UnitCost,
    decimal SellingPrice,
    decimal Stock,
    decimal StockValue,
    StockLevel Level,
    IReadOnlyList<MaterialLocationResponse> Locations,
    DateTimeOffset CreatedAt,
    uint Version,
    IReadOnlyDictionary<string, JsonElement> CustomFields,
    decimal Reserved = 0,
    decimal Available = 0);
