using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Reports.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Supply.Queries.GetSupplySuggestions;

internal sealed class GetSupplySuggestionsQueryHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : IQueryHandler<GetSupplySuggestionsQuery, PagedList<SupplySuggestion>>
{
    // One snapshot for the whole read: the page and the children loaded by split queries (and the total) come from the same data,
    // even while rows are added (a parent once came back without its children, a 500 under load).
    public async ValueTask<Result<PagedList<SupplySuggestion>>> Handle(GetSupplySuggestionsQuery query, CancellationToken cancellationToken) =>
        await unitOfWork.InSnapshotAsync(token => RunAsync(query, token), cancellationToken);

    private async Task<Result<PagedList<SupplySuggestion>>> RunAsync(GetSupplySuggestionsQuery query, CancellationToken cancellationToken)
    {
        var open = db.PurchaseRequests.AsNoTracking()
            .Where(p => p.MaterialId != null && !p.Stages.Any(s => s.Key == PurchaseStageKey.WarehouseReceipt && s.Done));

        // Low and empty cards are those under their minimum: StockLevels.Of as a database filter.
        var cards = db.Materials.AsNoTracking().Where(m => m.MinStock > 0 && m.Locations.Sum(l => l.Quantity) - m.Reserved < m.MinStock); // spec 13, C21: against what is free, not held
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            cards = cards.Where(m => m.Code.Contains(term) || m.Name.Contains(term));
        }

        if (query.HasOpenRequest is { } wanted)
        {
            cards = wanted
                ? cards.Where(m => open.Any(p => p.MaterialId == m.Id))
                : cards.Where(m => !open.Any(p => p.MaterialId == m.Id));
        }

        var total = await cards.CountAsync(cancellationToken);
        var page = await cards.OrderBy(m => m.Code)
            .Include(m => m.Locations)
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .ToListAsync(cancellationToken);

        var ids = page.Select(m => m.Id).ToList();
        var requests = await open.Where(p => ids.Contains(p.MaterialId!.Value))
            .OrderBy(p => p.Number)
            .Select(p => new { MaterialId = p.MaterialId!.Value, p.Id, p.Number })
            .ToListAsync(cancellationToken);
        var openByCard = requests.GroupBy(o => o.MaterialId).ToDictionary(g => g.Key, g => g.First());

        var items = page.Select(m =>
        {
            var target = m.MaxStock > 0 ? m.MaxStock : m.MinStock;
            var request = openByCard.GetValueOrDefault(m.Id);
            return new SupplySuggestion(
                new ReportItem(m.Id, m.Code, m.Name, m.Unit),
                m.Stock,
                m.MinStock,
                m.MaxStock,
                m.Level,
                Math.Max(0, Math.Round(target - m.Available, 2)),
                request?.Id,
                request?.Number,
                m.Reserved,
                m.Available);
        }).ToList();

        return new PagedList<SupplySuggestion>(items, Math.Max(query.Page.Page, 1), query.Page.Take, total);
    }
}
