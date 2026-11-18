using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Materials.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialById;

internal sealed class GetMaterialByIdQueryHandler(IApplicationDbContext db) : IQueryHandler<GetMaterialByIdQuery, MaterialResponse>
{
    public async ValueTask<Result<MaterialResponse>> Handle(GetMaterialByIdQuery query, CancellationToken cancellationToken)
    {
        var material = await db.Materials.AsNoTracking().Include(m => m.Locations).SingleOrDefaultAsync(m => m.Id == query.Id, cancellationToken);
        return material is null ? MaterialErrors.NotFound : material.ToResponse(await PlaceNames.LoadAsync(db, cancellationToken));
    }
}
