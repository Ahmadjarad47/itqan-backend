using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Reports.Queries.GetMovingItems;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Reports.GetMovingItems;

internal sealed class GetMovingItemsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("inventory/reports/moving", async (ISender sender, CancellationToken ct, Guid? warehouseId = null, int days = 30, int limit = 10) =>
                (await sender.Send(new GetMovingItemsQuery(warehouseId, days, limit), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.InventoryView)
            .RequireRateLimiting(RateLimits.Heavy)
            .WithTags(InventoryTags.Reports)
            .WithSummary("العناصر الأكثر حركة")
            .WithDescription("بأكتر عدد حركات بآخر days يوم، مع كمية الوارد والصادر. أول limit (1–100).");
}
