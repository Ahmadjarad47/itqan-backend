using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Warehouses.Common;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Warehouses.Queries.GetWarehousesFull;

internal sealed class GetWarehousesFullQueryHandler(IApplicationDbContext db) : IQueryHandler<GetWarehousesFullQuery, IReadOnlyList<WarehouseResponse>>
{
    public async ValueTask<Result<IReadOnlyList<WarehouseResponse>>> Handle(GetWarehousesFullQuery query, CancellationToken cancellationToken)
    {
        var warehouses = await db.Warehouses.AsNoTracking().Include(w => w.Shelves).ToListAsync(cancellationToken);
        return WarehouseOrder.DepthFirst(warehouses).ConvertAll(row => row.Warehouse.ToResponse());
    }
}
