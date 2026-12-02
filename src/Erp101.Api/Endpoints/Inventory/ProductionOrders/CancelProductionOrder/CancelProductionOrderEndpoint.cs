using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.ProductionOrders.Commands.CancelProductionOrder;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.ProductionOrders.CancelProductionOrder;

internal sealed class CancelProductionOrderEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("production-orders/{id:guid}/cancel", async (Guid id, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new CancelProductionOrderCommand(id, version), ct)).ToETagResult(http.Response, o => o.Version);
            })
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(InventoryTags.ProductionOrders)
            .WithSummary("إلغاء أمر إنتاج وتحرير حجزه (If-Match)")
            .WithDescription("الباقي من الحجز بيرجع متاح. الوحدات اللي انعملت بالانتقال للإنتاج بتضل. أمر ملغى مسبقاً: 409.");
}
