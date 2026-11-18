using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Warehouses.Common;

internal static class WarehouseMapping
{
    public static WarehouseResponse ToResponse(this Warehouse w) => new(
        w.Id,
        w.Code,
        w.Name,
        w.Address,
        w.Phones,
        w.ManagerId,
        w.ParentId,
        [.. w.Shelves.OrderBy(s => s.Code, CodeComparer.Instance).Select(s => new ShelfResponse(s.Id, s.Code, s.Name))],
        w.CreatedAt,
        w.Version);
}
