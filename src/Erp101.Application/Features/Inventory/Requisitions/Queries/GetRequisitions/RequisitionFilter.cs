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

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            var number = term.ToUpperInvariant(); // numbers are typed in either case
            filtered = filtered.Where(r => r.Number.Contains(term) || r.Number.Contains(number) || r.Requester.Contains(term)
                                           || db.Departments.Any(d => d.Id == r.DepartmentId && d.Name.Contains(term)));
        }

        return (counts, filtered);
    }

    /// <summary>The number breaks ties, so a row never moves between two pages.</summary>
    public static IQueryable<Requisition> Sorted(this IQueryable<Requisition> requisitions, RequisitionSort sort) => sort switch
    {
        RequisitionSort.Due => requisitions.OrderBy(r => r.DueDate).ThenByDescending(r => r.Number),
        RequisitionSort.Status => requisitions
            .OrderBy(r => r.Status == RequisitionStatus.New ? 0
                : r.Status == RequisitionStatus.Preparing ? 1
                : r.Status == RequisitionStatus.Ready ? 2
                : r.Status == RequisitionStatus.Delivered ? 3 : 4)
            .ThenBy(r => r.DueDate).ThenByDescending(r => r.Number),
        RequisitionSort.Number => requisitions.OrderByDescending(r => r.Number),
        _ => requisitions.OrderByDescending(r => r.RequestDate).ThenByDescending(r => r.Number),
    };
}
