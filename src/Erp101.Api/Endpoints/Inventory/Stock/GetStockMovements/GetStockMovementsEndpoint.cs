using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovements;
using Erp101.Domain.Inventory;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Stock.GetStockMovements;

internal sealed class GetStockMovementsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("stock/movements", async (
                    ISender sender,
                    CancellationToken ct,
                    Guid? materialId = null,
                    Guid? warehouseId = null,
                    string? type = null,
                    DateOnly? from = null,
                    DateOnly? to = null,
                    int page = 1,
                    int pageSize = 50) =>
            {
                var parsed = KebabCaseEnum.ParseQuery<StockMovementType>(type, nameof(type), out var problem);
                if (problem is not null)
                {
                    return problem;
                }

                var query = new GetStockMovementsQuery(materialId, warehouseId, parsed, from, to, new PageRequest(page, pageSize));
                return (await sender.Send(query, ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(InventoryTags.Stock)
            .WithSummary("سجل الحركات")
            .WithDescription("الأحدث أول، مرقّم. type: receipt | issue | writeoff | transfer | adjustment. from وto بتاريخ الحركة (yyyy-MM-dd).");
}
