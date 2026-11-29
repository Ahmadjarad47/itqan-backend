using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Reports.Queries.GetCriticalItems;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Reports.GetCriticalItems;

internal sealed class GetCriticalItemsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("inventory/reports/critical", async (ISender sender, CancellationToken ct, Guid? warehouseId = null) =>
                (await sender.Send(new GetCriticalItemsQuery(warehouseId), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.InventoryView)
            .RequireRateLimiting(RateLimits.Heavy)
            .WithTags(InventoryTags.Reports)
            .WithSummary("الحالات الحرجة")
            .WithDescription("بطاقات empty أو low أو over (حسب الرصيد الكلي، لأنه الحدود للبطاقة كلها)، النافد أول.");
}
