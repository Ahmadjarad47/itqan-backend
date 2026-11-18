using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Warehouses.Queries.GetWarehouses;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Warehouses.GetWarehouses;

internal sealed class GetWarehousesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("warehouses", async (ISender sender, CancellationToken ct) => (await sender.Send(new GetWarehousesQuery(), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(InventoryTags.Warehouses)
            .WithSummary("شجرة المستودعات")
            .WithDescription("مسطّحة عمقاً أولاً (كل مستودع رئيسي وبعده فروعه)، مع depth وpath وعدد الرفوف وعدد البطاقات وقيمة المخزون بالمستودع نفسه.");
}
