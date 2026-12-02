using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.ProductionOrders.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Queries.GetProductionOrderById;

internal sealed class GetProductionOrderByIdQueryHandler(IApplicationDbContext db) : IQueryHandler<GetProductionOrderByIdQuery, ProductionOrderResponse>
{
    public async ValueTask<Result<ProductionOrderResponse>> Handle(GetProductionOrderByIdQuery query, CancellationToken cancellationToken)
    {
        var order = await ProductionOrderViews.LoadAsync(db, query.Id, forChange: false, cancellationToken);
        return order is null
            ? ProductionOrderErrors.NotFound
            : await ProductionOrderViews.ToResponseAsync(db, order, unchecked_: null, serials: null, cancellationToken);
    }
}
