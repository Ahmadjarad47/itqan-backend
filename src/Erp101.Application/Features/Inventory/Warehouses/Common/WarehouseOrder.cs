using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Warehouses.Common;

internal static class WarehouseOrder
{
    /// <summary>
    /// The hierarchy depth first: each main warehouse (or one whose parent is not in the set) followed by its sub-warehouses, siblings by code.
    /// <c>Path</c> is «main / sub».
    /// </summary>
    public static List<(Warehouse Warehouse, int Depth, string Path)> DepthFirst(IReadOnlyCollection<Warehouse> warehouses)
    {
        var ids = warehouses.Select(w => w.Id).ToHashSet();
        var children = warehouses.ToLookup(w => w.ParentId is { } parent && ids.Contains(parent) ? parent : (Guid?)null);
        var rows = new List<(Warehouse, int, string)>();
        Walk(null, 0, string.Empty);
        return rows;

        void Walk(Guid? parentId, int depth, string path)
        {
            foreach (var w in children[parentId].OrderBy(w => w.Code, CodeComparer.Instance))
            {
                var fullPath = path.Length == 0 ? w.Name : $"{path} / {w.Name}";
                rows.Add((w, depth, fullPath));
                Walk(w.Id, depth + 1, fullPath);
            }
        }
    }
}
