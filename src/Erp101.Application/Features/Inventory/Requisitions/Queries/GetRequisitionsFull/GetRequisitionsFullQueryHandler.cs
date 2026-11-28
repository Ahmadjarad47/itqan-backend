using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Requisitions.Common;
using Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitions;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitionsFull;

internal sealed class GetRequisitionsFullQueryHandler(IApplicationDbContext db, TimeProvider time)
    : IQueryHandler<GetRequisitionsFullQuery, RequisitionsFullResponse>
{
    public async ValueTask<Result<RequisitionsFullResponse>> Handle(GetRequisitionsFullQuery query, CancellationToken cancellationToken)
    {
        var page = query.Filter.Page;
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var (counts, filtered) = await RequisitionFilter.ScopeAsync(db, query.Filter, today, cancellationToken);

        var total = await filtered.CountAsync(cancellationToken);
        var rows = await filtered
            .Include(r => r.Lines)
            .OrderByDescending(r => r.RequestDate).ThenByDescending(r => r.Number)
            .Skip(page.Skip)
            .Take(page.Take)
            .ToListAsync(cancellationToken);

        var items = await RequisitionView.BuildManyAsync(db, rows, today, cancellationToken); // the cards of every line in one read
        return new RequisitionsFullResponse(counts, new PagedList<RequisitionResponse>(items, Math.Max(page.Page, 1), page.Take, total));
    }
}
