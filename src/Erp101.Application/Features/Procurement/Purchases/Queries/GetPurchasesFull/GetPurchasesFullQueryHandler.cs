using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchases;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchasesFull;

internal sealed class GetPurchasesFullQueryHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : IQueryHandler<GetPurchasesFullQuery, PagedList<PurchaseResponse>>
{
    // One snapshot for the whole read: the page and the children loaded by split queries (and the total) come from the same data,
    // even while rows are added (a parent once came back without its children, a 500 under load).
    public async ValueTask<Result<PagedList<PurchaseResponse>>> Handle(GetPurchasesFullQuery query, CancellationToken cancellationToken) =>
        await unitOfWork.InSnapshotAsync(token => RunAsync(query, token), cancellationToken);

    private async Task<Result<PagedList<PurchaseResponse>>> RunAsync(GetPurchasesFullQuery query, CancellationToken cancellationToken)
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
