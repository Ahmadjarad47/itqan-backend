using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Reports.Queries.GetStagnantItems;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Reports.GetStagnantItems;

internal sealed class GetStagnantItemsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("inventory/reports/stagnant", async (ISender sender, CancellationToken ct, Guid? warehouseId = null, int days = 60) =>
                (await sender.Send(new GetStagnantItemsQuery(warehouseId, days), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.InventoryView)
            .RequireRateLimiting(RateLimits.Heavy)
            .WithTags(InventoryTags.Reports)
            .WithSummary("العناصر الراكدة")
            .WithDescription("بطاقات إلها رصيد وما طلع منها شي (صرف أو استهلاك أو إتلاف) من days يوم أو أكتر. warehouseId بيشمل فروعه.");
}
