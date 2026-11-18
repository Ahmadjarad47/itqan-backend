using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitions;

internal sealed class GetRequisitionsQueryHandler(IApplicationDbContext db, TimeProvider time) : IQueryHandler<GetRequisitionsQuery, RequisitionsResponse>
{
    public async ValueTask<Result<RequisitionsResponse>> Handle(GetRequisitionsQuery query, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var scoped = db.Requisitions.AsNoTracking()
            .Where(r => (query.WarehouseId == null || r.WarehouseId == query.WarehouseId) && (query.ProjectId == null || r.ProjectId == query.ProjectId));

        var open = scoped.Where(r => r.Status != RequisitionStatus.Delivered && r.Status != RequisitionStatus.Cancelled);
        var counts = new RequisitionCounts(
            await open.CountAsync(cancellationToken),
            await scoped.CountAsync(r => r.Status == RequisitionStatus.New, cancellationToken),
            await scoped.CountAsync(r => r.Status == RequisitionStatus.Preparing, cancellationToken),
            await scoped.CountAsync(r => r.Status == RequisitionStatus.Ready, cancellationToken),
            await open.CountAsync(r => r.DueDate < today, cancellationToken));

        var filtered = query.OpenOnly || query.OverdueOnly ? open : scoped;
        if (query.OverdueOnly)
        {
            filtered = filtered.Where(r => r.DueDate < today);
        }

        if (query.Status is { } status)
        {
            filtered = filtered.Where(r => r.Status == status);
        }

        var total = await filtered.CountAsync(cancellationToken);
        var items = await (
                from r in filtered
                join d in db.Departments on r.DepartmentId equals d.Id into departments
                from d in departments.DefaultIfEmpty()
                join p in db.Projects on r.ProjectId equals p.Id into projects
                from p in projects.DefaultIfEmpty()
                orderby r.RequestDate descending, r.Number descending
                select new RequisitionListItem(
                    r.Id,
                    r.Number,
                    r.Origin,
                    r.DepartmentId,
                    d == null ? null : d.Name,
                    r.Requester,
                    r.ProjectId,
                    p == null ? null : p.Code,
                    r.RequestDate,
                    r.DueDate,
                    r.WarehouseId,
                    r.Status,
                    r.Lines.Count,
                    r.Status != RequisitionStatus.Delivered && r.Status != RequisitionStatus.Cancelled && r.DueDate < today,
                    r.DeliveredAt))
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .ToListAsync(cancellationToken);

        return new RequisitionsResponse(counts, new PagedList<RequisitionListItem>(items, Math.Max(query.Page.Page, 1), query.Page.Take, total));
    }
}
