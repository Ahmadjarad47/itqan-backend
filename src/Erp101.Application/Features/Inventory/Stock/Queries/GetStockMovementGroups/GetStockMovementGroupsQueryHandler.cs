using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovementGroups;

internal sealed class GetStockMovementGroupsQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetStockMovementGroupsQuery, PagedList<StockMovementGroup>>
{
    public async ValueTask<Result<PagedList<StockMovementGroup>>> Handle(GetStockMovementGroupsQuery query, CancellationToken cancellationToken)
    {
        var movements = await query.Filter.ApplyAsync(db, cancellationToken);
        var rows =
            from m in movements
            join c in db.Materials on m.MaterialId equals c.Id
            select new Row
            {
                Id = m.Id, MaterialId = m.MaterialId, Code = c.Code, Name = c.Name, Date = m.Date, Type = m.Type,
                DocumentNo = m.DocumentNo, Source = m.Source, SupplierId = m.SupplierId,
                In = m.Quantity > 0 ? m.Quantity : 0,
                Out = m.Quantity < 0 ? -m.Quantity : 0,
                Value = (m.Quantity < 0 ? -m.Quantity : m.Quantity) * (m.UnitCost ?? c.UnitCost),
            };

        return query.By switch
        {
            MovementGrouping.Item => await PageAsync(
                rows.GroupBy(r => new { r.MaterialId, r.Code, r.Name })
                    .Select(g => new
                    {
                        g.Key.MaterialId, g.Key.Code, g.Key.Name,
                        Count = g.Count(), In = g.Sum(r => r.In), Out = g.Sum(r => r.Out), Value = g.Sum(r => r.Value),
                    })
                    .OrderByDescending(g => g.Count).ThenBy(g => g.Code),
                query.Page,
                g => new StockMovementGroup(g.MaterialId, g.Code, g.Name, null, null, null, null, null, null, g.Count, g.In, g.Out, g.Value),
                cancellationToken),
            MovementGrouping.Day => await PageAsync(
                rows.GroupBy(r => r.Date)
                    .Select(g => new { Date = g.Key, Count = g.Count(), In = g.Sum(r => r.In), Out = g.Sum(r => r.Out), Value = g.Sum(r => r.Value) })
                    .OrderByDescending(g => g.Date),
                query.Page,
                g => new StockMovementGroup(null, null, null, g.Date, null, null, null, null, null, g.Count, g.In, g.Out, g.Value),
                cancellationToken),
            MovementGrouping.Type => await PageAsync(
                rows.GroupBy(r => r.Type)
                    .Select(g => new { Type = g.Key, Count = g.Count(), In = g.Sum(r => r.In), Out = g.Sum(r => r.Out), Value = g.Sum(r => r.Value) })
                    .OrderByDescending(g => g.Count).ThenBy(g => g.Type),
                query.Page,
                g => new StockMovementGroup(null, null, null, null, g.Type, null, null, null, null, g.Count, g.In, g.Out, g.Value),
                cancellationToken),
            _ => await PageAsync(
                rows.GroupBy(r => new { r.Source, r.DocumentNo, r.SupplierId, Single = r.DocumentNo == "" ? (Guid?)r.Id : null })
                    .Select(g => new
                    {
                        g.Key.Source, g.Key.DocumentNo, g.Key.SupplierId, g.Key.Single, Date = g.Max(r => r.Date),
                        Count = g.Count(), In = g.Sum(r => r.In), Out = g.Sum(r => r.Out), Value = g.Sum(r => r.Value),
                    })
                    .OrderByDescending(g => g.Date).ThenBy(g => g.DocumentNo).ThenBy(g => g.Single),
                query.Page,
                g => new StockMovementGroup(
                    null, null, null, g.Date, null, g.DocumentNo, g.Source, g.SupplierId, g.Single, g.Count, g.In, g.Out, g.Value),
                cancellationToken),
        };
    }

    private static async Task<PagedList<StockMovementGroup>> PageAsync<T>(
        IQueryable<T> groups, PageRequest page, Func<T, StockMovementGroup> map, CancellationToken cancellationToken)
    {
        var total = await groups.CountAsync(cancellationToken);
        var rows = await groups.Skip(page.Skip).Take(page.Take).ToListAsync(cancellationToken);
        return new PagedList<StockMovementGroup>([.. rows.Select(map)], Math.Max(page.Page, 1), page.Take, total);
    }

    private sealed class Row
    {
        public Guid Id { get; init; }
        public Guid MaterialId { get; init; }
        public string Code { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public DateOnly Date { get; init; }
        public StockMovementType Type { get; init; }
        public string DocumentNo { get; init; } = string.Empty;
        public ReceiptSource? Source { get; init; }
        public Guid? SupplierId { get; init; }
        public decimal In { get; init; }
        public decimal Out { get; init; }
        public decimal Value { get; init; }
    }
}
