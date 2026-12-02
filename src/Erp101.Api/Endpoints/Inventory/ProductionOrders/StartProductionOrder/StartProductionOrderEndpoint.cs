using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.ProductionOrders.Commands.StartProductionOrder;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.ProductionOrders.StartProductionOrder;

internal sealed class StartProductionOrderEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("production-orders/{id:guid}/start", async (Guid id, StartProductionOrderRequest? r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new StartProductionOrderCommand(id, r?.AcknowledgeShortage ?? false, version), ct))
                    .ToETagResult(http.Response, o => o.Version);
            })
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(InventoryTags.ProductionOrders)
            .WithSummary("الانتقال للإنتاج: بتنعمل الوحدات بأرقامها التسلسلية (If-Match)")
            .WithDescription("مرة وحدة بس من حالة reserved (409 ProductionOrder.InvalidStatus). إذا في بطاقات ما انحجزت بالكامل لازم acknowledgeShortage=true "
                + "(422 Production.ShortageNotAcknowledged مع الناقص). بتنعمل quantity وحدة بحالة in-production بأرقام <رمز المشروع>_<n> المتسلسلة على المشروع، وبترجع بـ serials.");
}
