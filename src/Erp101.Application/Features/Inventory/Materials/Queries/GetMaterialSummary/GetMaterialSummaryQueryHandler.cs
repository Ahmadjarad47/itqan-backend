using Erp101.Application.Abstractions.Caching;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialSummary;

internal sealed class GetMaterialSummaryQueryHandler(IApplicationDbContext db, IVersionedCache cache)
    : IQueryHandler<GetMaterialSummaryQuery, MaterialSummaryResponse>
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(1);

    public async ValueTask<Result<MaterialSummaryResponse>> Handle(GetMaterialSummaryQuery query, CancellationToken cancellationToken) =>
        await cache.GetOrCreateAsync(CacheAreas.Inventory, "material-summary", Lifetime, ComputeAsync, cancellationToken);

    /// <summary>Added up by the database in one pass over the cards and their balances.</summary>
    private async Task<MaterialSummaryResponse> ComputeAsync(CancellationToken cancellationToken)
    {
        var totals = await db.Materials.AsNoTracking()
            .Select(m => new { m.MinStock, m.MaxStock, m.UnitCost, Stock = m.Locations.Sum(l => l.Quantity) })
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Cards = g.Count(),
                Value = g.Sum(m => m.Stock * m.UnitCost),
                Below = g.Count(m => m.MinStock > 0 && m.Stock < m.MinStock),
                Above = g.Count(m => m.MaxStock > 0 && m.Stock > m.MaxStock),
                Zero = g.Count(m => m.Stock <= 0),
            })
            .SingleOrDefaultAsync(cancellationToken);

        var categories = await db.Materials.AsNoTracking().Where(m => m.CategoryId != null)
            .GroupBy(m => m.CategoryId!.Value)
            .Select(g => new OptionUsage(g.Key, g.Count()))
            .ToListAsync(cancellationToken);
        var natures = await db.Materials.AsNoTracking().Where(m => m.NatureId != null)
            .GroupBy(m => m.NatureId!.Value)
            .Select(g => new OptionUsage(g.Key, g.Count()))
            .ToListAsync(cancellationToken);
        var usage = categories.Concat(natures)
            .GroupBy(u => u.OptionId)
            .Select(g => new OptionUsage(g.Key, g.Sum(u => u.Cards)))
            .ToList();

        return totals is null
            ? new MaterialSummaryResponse(0, 0, 0, 0, 0, usage)
            : new MaterialSummaryResponse(totals.Cards, Math.Round(totals.Value, 2), totals.Below, totals.Above, totals.Zero, usage);
    }
}
