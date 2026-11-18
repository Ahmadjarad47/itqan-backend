using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Reports.Common;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetMovingItems;

internal sealed class GetMovingItemsQueryHandler(IApplicationDbContext db, TimeProvider time) : IQueryHandler<GetMovingItemsQuery, IReadOnlyList<MovingItem>>
{
    public async ValueTask<Result<IReadOnlyList<MovingItem>>> Handle(GetMovingItemsQuery query, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var data = await InventoryData.LoadAsync(db, cancellationToken);
        var stats = await InventoryData.Movements(db, data.Scope(query.WarehouseId), today.AddDays(-query.Days))
            .GroupBy(m => m.MaterialId)
            .Select(g => new
            {
                MaterialId = g.Key,
                In = g.Where(m => m.Quantity > 0).Sum(m => m.Quantity),
                Out = -g.Where(m => m.Quantity < 0).Sum(m => m.Quantity),
                Count = g.Count(),
            })
            .ToListAsync(cancellationToken);

        var cards = data.Materials.ToDictionary(m => m.Id);
        return stats
            .Where(s => cards.ContainsKey(s.MaterialId))
            .OrderByDescending(s => s.Count)
            .ThenByDescending(s => s.In + s.Out)
            .Take(query.Limit)
            .Select(s =>
            {
                var m = cards[s.MaterialId];
                return new MovingItem(new ReportItem(m.Id, m.Code, m.Name, m.Unit), s.In, s.Out, s.Count);
            })
            .ToList();
    }
}
