using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.ProductionOrders.Commands.ReserveProductionOrder;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.ProductionOrders.ReserveProductionOrder;

internal sealed class ReserveProductionOrderEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("production-orders/{id:guid}/reserve", async (Guid id, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new ReserveProductionOrderCommand(id, version), ct)).ToETagResult(http.Response, o => o.Version);
            })
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(InventoryTags.ProductionOrders)
            .WithSummary("إعادة الحجز: تكملة الناقص من المتاح (If-Match)")
            .WithDescription("بعد وصول بضاعة. بيحجز من الرصيد المتاح (الرصيد − المحجوز) بس، ما بيلمس المحجوز لأوامر تانية. أمر ملغى: 409.");
}
