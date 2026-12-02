using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Materials.Common;

internal static class MaterialMapping
{
    public static MaterialResponse ToResponse(this Material m, PlaceNames places) => new(
        m.Id,
        m.Code,
        m.Name,
        m.Kind,
        m.Unit,
        m.MinStock,
        m.MaxStock,
        m.CategoryId,
        m.NatureId,
        m.CostMethod,
        m.MarginType,
        m.MarginValue,
        m.Notes,
        m.UnitCost,
        Math.Round(m.SellingPrice, 4),
        m.Stock,
        Math.Round(m.Stock * m.UnitCost, 2),
        m.Level,
        [.. m.Locations
            .Select(l => new MaterialLocationResponse(l.WarehouseId, places.WarehouseName(l.WarehouseId), l.ShelfId, places.ShelfCode(l.ShelfId), l.Quantity))
            .OrderBy(l => l.WarehouseName)
            .ThenBy(l => l.ShelfCode ?? string.Empty, CodeComparer.Instance)],
        m.CreatedAt,
        m.Version,
        m.CustomFields,
        m.Reserved,
        m.Available);
}
