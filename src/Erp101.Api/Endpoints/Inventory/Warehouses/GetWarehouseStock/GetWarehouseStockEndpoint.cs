using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Warehouses.Queries.GetWarehouseStock;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Warehouses.GetWarehouseStock;

internal sealed class GetWarehouseStockEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("warehouses/{id:guid}/stock", async (
                    Guid id,
                    ISender sender,
                    CancellationToken ct,
                    bool includeChildren = true,
                    Guid? shelfId = null,
                    string? q = null,
                    int page = 1,
                    int pageSize = 50) =>
                (await sender.Send(new GetWarehouseStockQuery(id, includeChildren, shelfId, q, new PageRequest(page, pageSize)), ct))
                    .ToHttpResult())
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(InventoryTags.Warehouses)
            .WithSummary("أرصدة مستودع مع الترقيم: سطر لكل بطاقة في كل موقع")
            .WithDescription("includeChildren بيضم المستودعات التابعة (الافتراضي true). q بالرمز أو الاسم. stockValue قيمة كل السطور المطابقة.");
}
