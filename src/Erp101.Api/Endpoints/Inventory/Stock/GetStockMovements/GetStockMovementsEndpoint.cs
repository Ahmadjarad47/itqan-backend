using Erp101.Api.Endpoints.Inventory.Stock.Common;
using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovements;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Stock.GetStockMovements;

internal sealed class GetStockMovementsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("stock/movements", async (
                    ISender sender, [AsParameters] StockMovementFilterParameters parameters, CancellationToken ct, int page = 1, int pageSize = 50) =>
            {
                if (parameters.ToFilter(out var problem) is not { } filter)
                {
                    return problem!;
                }

                return (await sender.Send(new GetStockMovementsQuery(filter, new PageRequest(page, pageSize)), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(InventoryTags.Stock)
            .WithSummary("سجل الحركات")
            .WithDescription("الأحدث أول، مرقّم. type: receipt | issue | writeoff | transfer | adjustment. direction: in | out (بدون المناقلات). "
                + "warehouseId بيشمل فروعه. q بالمادة أو المستند أو المرجع. from وto بتاريخ الحركة (yyyy-MM-dd).");
}
