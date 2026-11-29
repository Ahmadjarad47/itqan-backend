using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Reports.Queries.GetInventoryDashboard;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Reports.GetInventoryDashboard;

internal sealed class GetInventoryDashboardEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("inventory/dashboard", async (ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetInventoryDashboardQuery(), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.InventoryView)
            .RequireRateLimiting(RateLimits.Heavy)
            .WithTags(InventoryTags.Reports)
            .WithSummary("لوحة المستودعات")
            .WithDescription("المجاميع، وملخّص كل مستودع مع فروعه (البطاقات والكمية والقيمة والحركات بآخر 30 يوم)، والتنبيهات: "
                + "stock-empty | stock-low | stock-over | expired | expiring | requisition-overdue، بدرجة danger | warning | info.");
}
