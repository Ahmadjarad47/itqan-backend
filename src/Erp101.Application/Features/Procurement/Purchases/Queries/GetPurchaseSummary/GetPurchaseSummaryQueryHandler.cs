using Erp101.Application.Abstractions.Caching;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchases;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchaseSummary;

internal sealed class GetPurchaseSummaryQueryHandler(IApplicationDbContext db, TimeProvider time, IVersionedCache cache)
    : IQueryHandler<GetPurchaseSummaryQuery, PurchaseSummaryResponse>
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    /// <summary>Each figure reads every request, so they are computed once per purchase change (and day) and shared.</summary>
    public async ValueTask<Result<PurchaseSummaryResponse>> Handle(GetPurchaseSummaryQuery query, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        return await cache.GetOrCreateAsync(
            CacheAreas.Purchases, $"purchase-summary:{today:yyyy-MM-dd}", Lifetime, token => ComputeAsync(today, token), cancellationToken);
    }

    private async Task<PurchaseSummaryResponse> ComputeAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var requests = db.PurchaseRequests.AsNoTracking();
        Task<int> In(PurchaseState state) => requests.InState(state, today).CountAsync(cancellationToken);

        return new PurchaseSummaryResponse(
            await requests.CountAsync(cancellationToken),
            await In(PurchaseState.Open),
            await In(PurchaseState.AwaitingQuotes),
            await In(PurchaseState.Incoming),
            await In(PurchaseState.Late),
            await In(PurchaseState.Completed),
            await requests.CountAsync(p => p.ProjectId == null, cancellationToken),
            Math.Round(
                await requests
                    .SelectMany(p => p.Awards, (p, a) => new { p, a })
                    .SelectMany(x => x.p.Quotes.Where(q => q.Id == x.a.QuoteId), (x, q) => x.a.Quantity * q.UnitPrice)
                    .SumAsync(cancellationToken),
                2));
    }
}
