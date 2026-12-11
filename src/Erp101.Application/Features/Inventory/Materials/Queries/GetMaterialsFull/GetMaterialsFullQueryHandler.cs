using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Application.Features.Inventory.Materials.Queries.GetMaterials;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialsFull;

internal sealed class GetMaterialsFullQueryHandler(IApplicationDbContext db, IUnitOfWork unitOfWork) : IQueryHandler<GetMaterialsFullQuery, PagedList<MaterialResponse>>
{
    // One snapshot for the whole read: the page and the children loaded by split queries (and the total) come from the same data,
    // even while rows are added (a parent once came back without its children, a 500 under load).
    public async ValueTask<Result<PagedList<MaterialResponse>>> Handle(GetMaterialsFullQuery query, CancellationToken cancellationToken) =>
        await unitOfWork.InSnapshotAsync(token => RunAsync(query, token), cancellationToken);

    private async Task<Result<PagedList<MaterialResponse>>> RunAsync(GetMaterialsFullQuery query, CancellationToken cancellationToken)
    {
        var page = query.Filter.Page;
        var (rows, total, _) = await MaterialFilter.LoadPageAsync(db, query.Filter, cancellationToken); // with their locations
        var places = await PlaceNames.LoadAsync(db, cancellationToken); // one read of the warehouses and shelves for every row
        var items = rows.Select(m => m.ToResponse(places)).ToList();
        return new PagedList<MaterialResponse>(items, Math.Max(page.Page, 1), page.Take, total);
    }
}
