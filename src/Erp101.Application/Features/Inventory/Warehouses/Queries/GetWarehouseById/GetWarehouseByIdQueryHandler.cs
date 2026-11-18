using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Warehouses.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Warehouses.Queries.GetWarehouseById;

internal sealed class GetWarehouseByIdQueryHandler(IApplicationDbContext db) : IQueryHandler<GetWarehouseByIdQuery, WarehouseResponse>
{
    public async ValueTask<Result<WarehouseResponse>> Handle(GetWarehouseByIdQuery query, CancellationToken cancellationToken)
    {
        var warehouse = await db.Warehouses.AsNoTracking().Include(w => w.Shelves).SingleOrDefaultAsync(w => w.Id == query.Id, cancellationToken);
        return warehouse is null ? WarehouseErrors.NotFound : warehouse.ToResponse();
    }
}
