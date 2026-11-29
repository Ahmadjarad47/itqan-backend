using Erp101.Application.Common.Pagination;
using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Procurement.Suppliers.Queries.GetSuppliers;

/// <summary>
/// One page of suppliers. <paramref name="Search"/> matches the name, category, contact person or city;
/// <paramref name="Sort"/> is one of <see cref="Sorts"/> (by name when null, a leading "-" reverses);
/// <paramref name="Ids"/> reads exactly those suppliers, for showing the names a screen refers to.
/// </summary>
public sealed record GetSuppliersQuery(string? Search, string? Sort, IReadOnlyList<Guid>? Ids, PageRequest Page, string? Category = null)
    : IQuery<PagedList<SupplierListItem>>
{
    public static readonly IReadOnlyList<string> Sorts = ["name", "-name", "rating", "-rating", "city", "-city", "category", "-category"];
}
