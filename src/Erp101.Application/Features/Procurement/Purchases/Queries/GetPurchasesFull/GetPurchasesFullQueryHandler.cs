using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchases;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchasesFull;

internal sealed class GetPurchasesFullQueryHandler(IApplicationDbContext db, TimeProvider time)
    : IQueryHandler<GetPurchasesFullQuery, PagedList<PurchaseResponse>>
{
    public async ValueTask<Result<PagedList<PurchaseResponse>>> Handle(GetPurchasesFullQuery query, CancellationToken cancellationToken)
    {
        var page = query.Filter.Page;
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var requests = PurchaseFilter.Apply(db.PurchaseRequests.AsNoTracking(), query.Filter, today);

        var total = await requests.CountAsync(cancellationToken);
        var rows = await requests
            .Include(p => p.Stages)
            .Include(p => p.Contacts)
            .Include(p => p.Quotes)
            .Include(p => p.Awards)
            .Include(p => p.EtaRevisions)
            .OrderByDescending(p => p.Number)
            .Skip(page.Skip)
            .Take(page.Take)
            .ToListAsync(cancellationToken);

        var items = await PurchaseView.BuildManyAsync(db, rows, today, cancellationToken); // names and codes of every row in three reads
        return new PagedList<PurchaseResponse>(items, Math.Max(page.Page, 1), page.Take, total);
    }
}
