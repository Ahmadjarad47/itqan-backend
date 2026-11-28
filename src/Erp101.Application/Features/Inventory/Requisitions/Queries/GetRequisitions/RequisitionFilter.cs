using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitions;

/// <summary>The counts and the filtered set of the requisition list, shared by the list and by <c>view=full</c>.</summary>
internal static class RequisitionFilter
{
    public static async Task<(RequisitionCounts Counts, IQueryable<Requisition> Filtered)> ScopeAsync(
        IApplicationDbContext db, GetRequisitionsQuery query, DateOnly today, CancellationToken cancellationToken)
    {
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

        return (counts, filtered);
    }
}
