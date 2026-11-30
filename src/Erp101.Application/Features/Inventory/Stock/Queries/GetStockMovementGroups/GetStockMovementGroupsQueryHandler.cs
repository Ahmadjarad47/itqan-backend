using Erp101.Application.Abstractions.Caching;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovementGroups;

internal sealed class GetStockMovementGroupsQueryHandler(IApplicationDbContext db, IVersionedCache cache)
    : IQueryHandler<GetStockMovementGroupsQuery, PagedList<StockMovementGroup>>
{
    private static readonly TimeSpan TotalLifetime = TimeSpan.FromMinutes(10); // dropped sooner by any inventory change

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

        // Counting the groups reads every matching movement; it only changes with the inventory, so it is shared until then.
        var countKey = $"movement-groups:{query.By}:{query.Filter.CacheKey}";
        Task<int> Total(IQueryable<object> groups) =>
            cache.GetOrCreateAsync(CacheAreas.Inventory, countKey, TotalLifetime, groups.CountAsync, cancellationToken);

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
                Total,
                query.Page,
                g => new StockMovementGroup(g.MaterialId, g.Code, g.Name, null, null, null, null, null, null, g.Count, g.In, g.Out, g.Value),
                cancellationToken),
            MovementGrouping.Day => await PageAsync(
                rows.GroupBy(r => r.Date)
                    .Select(g => new { Date = g.Key, Count = g.Count(), In = g.Sum(r => r.In), Out = g.Sum(r => r.Out), Value = g.Sum(r => r.Value) })
                    .OrderByDescending(g => g.Date),
                Total,
                query.Page,
                g => new StockMovementGroup(null, null, null, g.Date, null, null, null, null, null, g.Count, g.In, g.Out, g.Value),
                cancellationToken),
            MovementGrouping.Type => await PageAsync(
                rows.GroupBy(r => r.Type)
                    .Select(g => new { Type = g.Key, Count = g.Count(), In = g.Sum(r => r.In), Out = g.Sum(r => r.Out), Value = g.Sum(r => r.Value) })
                    .OrderByDescending(g => g.Count).ThenBy(g => g.Type),
                Total,
                query.Page,
                g => new StockMovementGroup(null, null, null, null, g.Type, null, null, null, null, g.Count, g.In, g.Out, g.Value),
                cancellationToken),
            _ => await DocumentsAsync(movements, rows, Total, query.Page, cancellationToken),
        };
    }

    /// <summary>
    /// A document is placed by its newest movement, and there are far more documents than a page shows. So the page is
    /// looked for among the newest movements only: every document with a movement on or after a date comes before all the
    /// others. The window grows until it holds the page (a page far down reads the whole ledger), and only the page's
    /// documents are then added up, over all their movements.
    /// </summary>
    private static async Task<PagedList<StockMovementGroup>> DocumentsAsync(
        IQueryable<StockMovement> movements,
        IQueryable<Row> rows,
        Func<IQueryable<object>, Task<int>> countAsync,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        var total = await countAsync(rows.GroupBy(r => new { r.Source, r.DocumentNo, r.SupplierId, Single = r.DocumentNo == "" ? (Guid?)r.Id : null })
            .Select(g => (object)g.Key.DocumentNo));
        var number = Math.Max(page.Page, 1);
        if (page.Skip >= total)
        {
            return new PagedList<StockMovementGroup>([], number, page.Take, total);
        }

        var keys = new List<DocumentKey>();
        for (long reach = page.Skip + page.Take; ; reach *= 4)
        {
            DateOnly? since = reach > int.MaxValue
                ? null
                : await movements.OrderByDescending(m => m.Date)
                    .Select(m => (DateOnly?)m.Date)
                    .Skip((int)reach - 1)
                    .FirstOrDefaultAsync(cancellationToken);
            var window = since is { } date ? rows.Where(r => r.Date >= date) : rows;
            keys = await window
                .GroupBy(r => new { r.Source, r.DocumentNo, r.SupplierId, Single = r.DocumentNo == "" ? (Guid?)r.Id : null })
                .Select(g => new { g.Key.Source, g.Key.DocumentNo, g.Key.SupplierId, g.Key.Single, Date = g.Max(r => r.Date) })
                .OrderByDescending(g => g.Date).ThenBy(g => g.DocumentNo).ThenBy(g => g.Single)
                .Skip(page.Skip)
                .Take(page.Take)
                .Select(g => new DocumentKey(g.Source, g.DocumentNo, g.SupplierId, g.Single, g.Date))
                .ToListAsync(cancellationToken);

            // A full page, or the last one, or there is nothing older left to look at.
            if (keys.Count >= Math.Min(page.Take, total - page.Skip) || since is null)
            {
                break;
            }
        }

        var documents = keys.Where(k => k.Single is null).Select(k => k.DocumentNo).Distinct().ToList();
        var singles = keys.Where(k => k.Single is not null).Select(k => k.Single!.Value).ToList();
        var sums = (await rows
                .Where(r => (r.DocumentNo != "" && documents.Contains(r.DocumentNo)) || singles.Contains(r.Id))
                .GroupBy(r => new { r.Source, r.DocumentNo, r.SupplierId, Single = r.DocumentNo == "" ? (Guid?)r.Id : null })
                .Select(g => new
                {
                    g.Key.Source, g.Key.DocumentNo, g.Key.SupplierId, g.Key.Single,
                    Count = g.Count(), In = g.Sum(r => r.In), Out = g.Sum(r => r.Out), Value = g.Sum(r => r.Value),
                })
                .ToListAsync(cancellationToken))
            // two suppliers may use the same number: only the page's own groups are picked out
            .ToDictionary(g => (g.Source, g.DocumentNo, g.SupplierId, g.Single));

        var items = keys.Select(k =>
        {
            var sum = sums[(k.Source, k.DocumentNo, k.SupplierId, k.Single)];
            return new StockMovementGroup(
                null, null, null, k.Date, null, k.DocumentNo, k.Source, k.SupplierId, k.Single, sum.Count, sum.In, sum.Out, sum.Value);
        }).ToList();
        return new PagedList<StockMovementGroup>(items, number, page.Take, total);
    }

    private static async Task<PagedList<StockMovementGroup>> PageAsync<T>(
        IQueryable<T> groups,
        Func<IQueryable<object>, Task<int>> countAsync,
        PageRequest page,
        Func<T, StockMovementGroup> map,
        CancellationToken cancellationToken)
        where T : class
    {
        var total = await countAsync(groups);
        var rows = await groups.Skip(page.Skip).Take(page.Take).ToListAsync(cancellationToken);
        return new PagedList<StockMovementGroup>([.. rows.Select(map)], Math.Max(page.Page, 1), page.Take, total);
    }

    private sealed record DocumentKey(ReceiptSource? Source, string DocumentNo, Guid? SupplierId, Guid? Single, DateOnly Date);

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
