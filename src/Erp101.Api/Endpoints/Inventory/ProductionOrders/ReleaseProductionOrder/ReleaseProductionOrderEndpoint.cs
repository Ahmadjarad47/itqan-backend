using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.ProductionOrders.Commands.ReleaseProductionOrder;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.ProductionOrders.ReleaseProductionOrder;

internal sealed class ReleaseProductionOrderEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("production-orders/{id:guid}/release", async (Guid id, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new ReleaseProductionOrderCommand(id, version), ct)).ToETagResult(http.Response, o => o.Version);
            })
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(InventoryTags.ProductionOrders)
            .WithSummary("تحرير الباقي من الحجز بدون إلغاء الأمر (If-Match)")
            .WithDescription("لأمر خلص صرفه وضل منه محجوز. الأمر بيضل بحالته.");
}
