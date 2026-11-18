using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Reports.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetExpiringLots;

internal sealed class GetExpiringLotsQueryHandler(IApplicationDbContext db, TimeProvider time) : IQueryHandler<GetExpiringLotsQuery, IReadOnlyList<ExpiringLot>>
{
    public async ValueTask<Result<IReadOnlyList<ExpiringLot>>> Handle(GetExpiringLotsQuery query, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var data = await InventoryData.LoadAsync(db, cancellationToken);
        var lots = await StockReports.ExpiringAsync(db, data, data.Scope(query.WarehouseId), query.Days, today, cancellationToken);
        return lots
            .Select(x => new ExpiringLot(
                new ReportItem(x.Material.Id, x.Material.Code, x.Material.Name, x.Material.Unit),
                x.Lot.Quantity,
                x.Lot.ExpiryDate!.Value,
                x.Days,
                x.Lot.Reference))
            .ToList();
    }
}
