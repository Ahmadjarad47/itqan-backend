using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Application.Features.Inventory.Materials.Queries.GetMaterials;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialsFull;

internal sealed class GetMaterialsFullQueryHandler(IApplicationDbContext db) : IQueryHandler<GetMaterialsFullQuery, PagedList<MaterialResponse>>
{
    public async ValueTask<Result<PagedList<MaterialResponse>>> Handle(GetMaterialsFullQuery query, CancellationToken cancellationToken)
    {
        var page = query.Filter.Page;
        var (rows, _) = await MaterialFilter.LoadAsync(db, query.Filter, cancellationToken); // the cards come with their locations
        var places = await PlaceNames.LoadAsync(db, cancellationToken); // one read of the warehouses and shelves for every row
        var items = rows.Skip(page.Skip).Take(page.Take).Select(m => m.ToResponse(places)).ToList();
        return new PagedList<MaterialResponse>(items, Math.Max(page.Page, 1), page.Take, rows.Count);
    }
}
