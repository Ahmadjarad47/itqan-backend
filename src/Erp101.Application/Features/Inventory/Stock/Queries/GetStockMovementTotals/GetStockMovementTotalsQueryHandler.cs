using Erp101.Application.Abstractions.Caching;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovementTotals;

internal sealed class GetStockMovementTotalsQueryHandler(IApplicationDbContext db, IVersionedCache cache)
    : IQueryHandler<GetStockMovementTotalsQuery, StockMovementTotalsResponse>
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(1);

    public async ValueTask<Result<StockMovementTotalsResponse>> Handle(GetStockMovementTotalsQuery query, CancellationToken cancellationToken) =>
        await cache.GetOrCreateAsync(
            CacheAreas.Inventory,
            $"movement-totals:{query.Filter.CacheKey}",
            Lifetime,
            async token =>
            {
                var movements = await query.Filter.ApplyAsync(db, token);
                var totals = await movements
                    .Where(m => m.Type != StockMovementType.Transfer)
                    .GroupBy(_ => 1)
                    .Select(g => new StockMovementTotalsResponse(
                        g.Count(m => m.Quantity > 0),
                        g.Sum(m => m.Quantity > 0 ? m.Quantity * (m.UnitCost ?? 0) : 0),
                        g.Count(m => m.Quantity < 0),
                        g.Sum(m => m.Quantity < 0 ? -m.Quantity * (m.UnitCost ?? 0) : 0)))
                    .SingleOrDefaultAsync(token);
                return totals ?? new StockMovementTotalsResponse(0, 0, 0, 0);
            },
            cancellationToken);
}
