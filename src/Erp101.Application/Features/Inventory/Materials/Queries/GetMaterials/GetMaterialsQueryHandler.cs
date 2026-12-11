using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterials;

/// <summary>See <see cref="MaterialFilter"/> for how the cards are read and paged.</summary>
internal sealed class GetMaterialsQueryHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : IQueryHandler<GetMaterialsQuery, PagedList<MaterialListItem>>
{
    // One snapshot for the whole read: the page and the children loaded by split queries (and the total) come from the same data,
    // even while rows are added (a parent once came back without its children, a 500 under load).
    public async ValueTask<Result<PagedList<MaterialListItem>>> Handle(GetMaterialsQuery query, CancellationToken cancellationToken) =>
        await unitOfWork.InSnapshotAsync(token => RunAsync(query, token), cancellationToken);

    private async Task<Result<PagedList<MaterialListItem>>> RunAsync(GetMaterialsQuery query, CancellationToken cancellationToken)
    {
        var (rows, total, scope) = await MaterialFilter.LoadPageAsync(db, query, cancellationToken);

        var items = rows
            .Select(m => new MaterialListItem(
                m.Id,
                m.Code,
                m.Name,
                m.Kind,
                m.Unit,
                m.CategoryId,
                m.NatureId,
                m.CostMethod,
                m.Stock,
                scope is null ? null : m.Locations.Where(l => scope.Contains(l.WarehouseId)).Sum(l => l.Quantity),
                m.MinStock,
                m.MaxStock,
                m.UnitCost,
                Math.Round(m.Stock * m.UnitCost, 2),
                m.Level,
                m.CustomFields,
                m.Reserved,
                m.Available))
            .ToList();

        return new PagedList<MaterialListItem>(items, Math.Max(query.Page.Page, 1), query.Page.Take, total);
    }
}
