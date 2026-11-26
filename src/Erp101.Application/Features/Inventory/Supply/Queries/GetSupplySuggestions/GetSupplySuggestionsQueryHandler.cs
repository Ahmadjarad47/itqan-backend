using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Reports.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Supply.Queries.GetSupplySuggestions;

internal sealed class GetSupplySuggestionsQueryHandler(IApplicationDbContext db) : IQueryHandler<GetSupplySuggestionsQuery, IReadOnlyList<SupplySuggestion>>
{
    public async ValueTask<Result<IReadOnlyList<SupplySuggestion>>> Handle(GetSupplySuggestionsQuery query, CancellationToken cancellationToken)
    {
        var data = await InventoryData.LoadAsync(db, cancellationToken);
        var open = await db.PurchaseRequests.AsNoTracking()
            .Where(p => p.MaterialId != null && !p.Stages.Any(s => s.Key == PurchaseStageKey.WarehouseReceipt && s.Done))
            .OrderBy(p => p.Number)
            .Select(p => new { MaterialId = p.MaterialId!.Value, p.Id, p.Number })
            .ToListAsync(cancellationToken);
        var openByCard = open.GroupBy(o => o.MaterialId).ToDictionary(g => g.Key, g => g.First());

        return data.Materials
            .Where(m => m.Level is StockLevel.Low or StockLevel.Empty)
            .OrderBy(m => m.Code)
            .Select(m =>
            {
                var target = m.MaxStock > 0 ? m.MaxStock : m.MinStock;
                var hasOpen = openByCard.TryGetValue(m.Id, out var request);
                return new SupplySuggestion(
                    new ReportItem(m.Id, m.Code, m.Name, m.Unit),
                    m.Stock,
                    m.MinStock,
                    m.MaxStock,
                    m.Level,
                    Math.Max(0, Math.Round(target - m.Stock, 2)),
                    hasOpen ? request!.Id : null,
                    hasOpen ? request!.Number : null);
            })
            .ToList();
    }
}
