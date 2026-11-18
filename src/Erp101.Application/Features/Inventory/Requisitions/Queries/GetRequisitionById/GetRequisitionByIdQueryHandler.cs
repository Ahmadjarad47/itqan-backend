using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Requisitions.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitionById;

internal sealed class GetRequisitionByIdQueryHandler(IApplicationDbContext db, TimeProvider time) : IQueryHandler<GetRequisitionByIdQuery, RequisitionResponse>
{
    public async ValueTask<Result<RequisitionResponse>> Handle(GetRequisitionByIdQuery query, CancellationToken cancellationToken)
    {
        var requisition = await db.Requisitions.AsNoTracking().Include(r => r.Lines).SingleOrDefaultAsync(r => r.Id == query.Id, cancellationToken);
        return requisition is null
            ? RequisitionErrors.NotFound
            : await RequisitionView.BuildAsync(db, requisition, DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime), cancellationToken);
    }
}
