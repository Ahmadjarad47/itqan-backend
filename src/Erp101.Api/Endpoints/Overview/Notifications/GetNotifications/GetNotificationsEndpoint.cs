using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Overview.Notifications.Queries.GetNotifications;
using Mediator;

namespace Erp101.Api.Endpoints.Overview.Notifications.GetNotifications;

internal sealed class GetNotificationsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("notifications", async (ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetNotificationsQuery(), ct)).ToHttpResult())
            .RequireAuthorization()
            .WithTags(OverviewTags.Dashboard)
            .WithSummary("تنبيهات المستخدم")
            .WithDescription("total لكل التنبيهات، و items أول عشرة من كل نوع. كل نوع يظهر فقط لمن يملك صلاحية قسمه.");
}
