using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboard;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Overview.Dashboard.GetDashboard;

internal sealed class GetDashboardEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("dashboard", async (ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetDashboardQuery(), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.DashboardView)
            .RequireRateLimiting(RateLimits.Heavy)
            .WithTags(OverviewTags.Dashboard)
            .WithSummary("لوحة القيادة (قديمة: استخدم dashboard/analytics)")
            .WithDescription("أرقام محسوبة على كل البيانات: المشاريع، مكونات الشجرة وقرار التصنيع/الشراء، طلبات الشراء ومراحلها، "
                + "العمليات (الجارية والمتأخرة وأقرب سبع)، والمهام. القسم الذي لا يملك المستخدم صلاحيته يرجع null وليس صفراً.");
}
