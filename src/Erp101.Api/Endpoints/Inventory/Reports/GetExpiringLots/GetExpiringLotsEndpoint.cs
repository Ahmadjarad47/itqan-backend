using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Reports.Queries.GetExpiringLots;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Reports.GetExpiringLots;

internal sealed class GetExpiringLotsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("inventory/reports/expiring", async (ISender sender, CancellationToken ct, Guid? warehouseId = null, int days = 30) =>
                (await sender.Send(new GetExpiringLotsQuery(warehouseId, days), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.InventoryView)
            .RequireRateLimiting(RateLimits.Heavy)
            .WithTags(InventoryTags.Reports)
            .WithSummary("الصلاحية")
            .WithDescription("الدفعات الباقية اللي بتنتهي خلال days يوم أو انتهت (days سالب)، الأقرب أول.");
}
