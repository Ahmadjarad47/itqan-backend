using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Reports.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetStagnantItems;

internal sealed class GetStagnantItemsQueryHandler(IApplicationDbContext db, TimeProvider time) : IQueryHandler<GetStagnantItemsQuery, IReadOnlyList<StagnantItem>>
{
    private static readonly StockMovementType[] Outgoing = [StockMovementType.Issue, StockMovementType.Consumption, StockMovementType.Writeoff];

    public async ValueTask<Result<IReadOnlyList<StagnantItem>>> Handle(GetStagnantItemsQuery query, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var data = await InventoryData.LoadAsync(db, cancellationToken);
        var scope = data.Scope(query.WarehouseId);
        var dates = await InventoryData.Movements(db, scope)
            .GroupBy(m => m.MaterialId)
            .Select(g => new
            {
                MaterialId = g.Key,
                First = g.Min(m => m.Date),
                LastOut = g.Where(m => Outgoing.Contains(m.Type)).Max(m => (DateOnly?)m.Date),
            })
            .ToDictionaryAsync(x => x.MaterialId, cancellationToken);

        return data.Materials
            .Select(m =>
            {
                var quantity = InventoryData.QuantityIn(m, scope);
                var found = dates.TryGetValue(m.Id, out var d);
                DateOnly? last = found ? d!.LastOut : null;

                // Never went out: idle since its stock first arrived (else since the card was created).
                var since = last ?? (found ? d!.First : DateOnly.FromDateTime(m.CreatedAt.UtcDateTime));
                return new StagnantItem(
                    new ReportItem(m.Id, m.Code, m.Name, m.Unit), quantity, Math.Round(quantity * m.UnitCost, 2), last, today.DayNumber - since.DayNumber);
            })
            .Where(x => x.Quantity > 0 && x.IdleDays >= query.Days)
            .OrderByDescending(x => x.IdleDays)
            .ThenByDescending(x => x.Value)
            .ToList();
    }
}
