using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Reports.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetCriticalItems;

internal sealed class GetCriticalItemsQueryHandler(IApplicationDbContext db) : IQueryHandler<GetCriticalItemsQuery, IReadOnlyList<CriticalItem>>
{
    public async ValueTask<Result<IReadOnlyList<CriticalItem>>> Handle(GetCriticalItemsQuery query, CancellationToken cancellationToken)
    {
        var data = await InventoryData.LoadAsync(db, cancellationToken);
        return StockReports.Critical(data, data.Scope(query.WarehouseId))
            .Select(x => new CriticalItem(
                new ReportItem(x.Material.Id, x.Material.Code, x.Material.Name, x.Material.Unit),
                x.Quantity,
                x.Material.Stock,
                x.Material.MinStock,
                x.Material.MaxStock,
                x.Level))
            .ToList();
    }
}
