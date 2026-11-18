using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.CatalogOptions.Common;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.CatalogOptions.Queries.GetCatalogOptions;

internal sealed class GetCatalogOptionsQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetCatalogOptionsQuery, IReadOnlyList<CatalogOptionResponse>>
{
    public async ValueTask<Result<IReadOnlyList<CatalogOptionResponse>>> Handle(GetCatalogOptionsQuery query, CancellationToken cancellationToken) =>
        await db.CatalogOptions.AsNoTracking()
            .Where(o => query.List == null || o.List == query.List)
            .OrderBy(o => o.List).ThenBy(o => o.Name)
            .Select(o => new CatalogOptionResponse(
                o.Id, o.List, o.Name, o.Code, db.Materials.Count(m => m.CategoryId == o.Id || m.NatureId == o.Id), o.Version))
            .ToListAsync(cancellationToken);
}
