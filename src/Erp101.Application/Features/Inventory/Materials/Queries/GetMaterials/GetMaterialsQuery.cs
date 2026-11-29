using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterials;

/// <summary>
/// <paramref name="Search"/> matches code or name. <paramref name="WarehouseId"/> keeps cards stored in that warehouse
/// or its sub-warehouses. <paramref name="Level"/> uses the total stock (limits are per card). Ordered by code.
/// </summary>
public sealed record GetMaterialsQuery(
    string? Search,
    MaterialKind? Kind,
    Guid? CategoryId,
    Guid? WarehouseId,
    StockLevel? Level,
    PageRequest Page,
    Guid? NatureId = null,
    string? Sort = null,
    string? Code = null) : IQuery<PagedList<MaterialListItem>>
{
    /// <summary>By code when null; a leading "-" reverses. Ties are settled by the code, which is unique.</summary>
    public static readonly IReadOnlyList<string> Sorts = ["code", "-code", "name", "-name", "stock", "-stock", "value", "-value"];
}
