using System.Text.Json;
using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterials;

/// <summary><see cref="WarehouseStock"/> is the quantity in the filtered warehouse (and its sub-warehouses); null without that filter.</summary>
public sealed record MaterialListItem(
    Guid Id,
    string Code,
    string Name,
    MaterialKind Kind,
    UnitOfMeasure Unit,
    Guid? CategoryId,
    Guid? NatureId,
    CostMethod CostMethod,
    decimal Stock,
    decimal? WarehouseStock,
    decimal MinStock,
    decimal MaxStock,
    decimal UnitCost,
    decimal StockValue,
    StockLevel Level,
    IReadOnlyDictionary<string, JsonElement> CustomFields,
    decimal Reserved = 0,
    decimal Available = 0);
