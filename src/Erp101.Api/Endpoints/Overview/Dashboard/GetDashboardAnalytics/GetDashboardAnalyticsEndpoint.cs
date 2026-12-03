using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboardAnalytics;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Overview.Dashboard.GetDashboardAnalytics;

internal sealed class GetDashboardAnalyticsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("dashboard/analytics", async (ISender sender, CancellationToken ct, int range = GetDashboardAnalyticsQuery.DefaultRange) =>
                (await sender.Send(new GetDashboardAnalyticsQuery(range), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.DashboardView)
            .RequireRateLimiting(RateLimits.Heavy)
            .WithTags(OverviewTags.Dashboard)
            .WithSummary("تحليلات لوحة القيادة")
            .WithDescription("range = 7 أو 30 أو 90 يوماً (الافتراضي 30). مؤشرات مع المقارنة بالفترة السابقة وسلاسل زمنية (يومية حتى 30 يوماً "
                + "وأسبوعية بعدها)، وتوزيعات، وقوائم ما يحتاج متابعة (أعلى عشرة). القسم الذي لا يملك المستخدم صلاحيته يرجع null، "
                + "وقيمة أوامر الشراء (spend) تحتاج costing.view.");
}
