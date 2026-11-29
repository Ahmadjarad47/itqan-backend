using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Warehouses.Queries.GetShelfUsage;

internal sealed class GetShelfUsageQueryHandler(IApplicationDbContext db) : IQueryHandler<GetShelfUsageQuery, IReadOnlyList<ShelfUsage>>
{
    public async ValueTask<Result<IReadOnlyList<ShelfUsage>>> Handle(GetShelfUsageQuery query, CancellationToken cancellationToken)
    {
        if (!await db.Warehouses.AsNoTracking().AnyAsync(w => w.Id == query.WarehouseId, cancellationToken))
        {
            return WarehouseErrors.NotFound;
        }

        var usage = await db.Materials.AsNoTracking()
            .SelectMany(m => m.Locations)
            .Where(l => l.WarehouseId == query.WarehouseId && l.ShelfId != null)
            .GroupBy(l => l.ShelfId!.Value)
            .Select(g => new { ShelfId = g.Key, Items = g.Count(l => l.Quantity > 0), Quantity = g.Sum(l => l.Quantity) })
            .ToListAsync(cancellationToken);

        return usage.Select(u => new ShelfUsage(u.ShelfId, u.Items, u.Quantity)).ToList();
    }
}
