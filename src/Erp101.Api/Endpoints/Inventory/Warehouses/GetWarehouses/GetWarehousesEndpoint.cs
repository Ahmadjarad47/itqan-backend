using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Warehouses.Queries.GetWarehouses;
using Erp101.Application.Features.Inventory.Warehouses.Queries.GetWarehousesFull;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Warehouses.GetWarehouses;

internal sealed class GetWarehousesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("warehouses", async (ISender sender, CancellationToken ct, string? view = null) =>
            {
                var full = ListView.IsFull(view, out var problem);
                if (problem is not null)
                {
                    return problem;
                }

                return full
                    ? (await sender.Send(new GetWarehousesFullQuery(), ct)).ToHttpResult()
                    : (await sender.Send(new GetWarehousesQuery(), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(InventoryTags.Warehouses)
            .WithSummary("شجرة المستودعات")
            .WithDescription("مسطّحة عمقاً أولاً (كل مستودع رئيسي وبعده فروعه)، مع depth وpath وعدد الرفوف وعدد البطاقات وقيمة المخزون بالمستودع نفسه. "
                + "view=full: بنفس الترتيب، وكل عنصر هو نفس رد GET warehouses/{id} (الرفوف shelves والنسخة version) بدل صف القائمة.");
}
