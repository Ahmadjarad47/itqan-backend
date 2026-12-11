using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Requisitions.Common;
using Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitions;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitionsFull;

internal sealed class GetRequisitionsFullQueryHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time)
    : IQueryHandler<GetRequisitionsFullQuery, RequisitionsFullResponse>
{
    // One snapshot for the whole read: the page and the children loaded by split queries (and the total) come from the same data,
    // even while rows are added (a parent once came back without its children, a 500 under load).
    public async ValueTask<Result<RequisitionsFullResponse>> Handle(GetRequisitionsFullQuery query, CancellationToken cancellationToken) =>
        await unitOfWork.InSnapshotAsync(token => RunAsync(query, token), cancellationToken);

    private async Task<Result<RequisitionsFullResponse>> RunAsync(GetRequisitionsFullQuery query, CancellationToken cancellationToken)
    {
        var page = query.Filter.Page;
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var (counts, filtered) = await RequisitionFilter.ScopeAsync(db, query.Filter, today, cancellationToken);

        var total = await filtered.CountAsync(cancellationToken);
        var rows = await filtered
            .Include(r => r.Lines)
            .Sorted(query.Filter.Sort)
            .Skip(page.Skip)
            .Take(page.Take)
            .ToListAsync(cancellationToken);

        var items = await RequisitionView.BuildManyAsync(db, rows, today, cancellationToken); // the cards of every line in one read
        return new RequisitionsFullResponse(counts, new PagedList<RequisitionResponse>(items, Math.Max(page.Page, 1), page.Take, total));
    }
}
