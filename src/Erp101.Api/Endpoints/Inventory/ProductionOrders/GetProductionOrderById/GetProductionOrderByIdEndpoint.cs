using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.ProductionOrders.Queries.GetProductionOrderById;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.ProductionOrders.GetProductionOrderById;

internal sealed class GetProductionOrderByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("production-orders/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetProductionOrderByIdQuery(id), ct)).ToETagResult(response, o => o.Version))
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(InventoryTags.ProductionOrders)
            .WithSummary("أمر إنتاج مع الحجوزات (بيرجع ETag)")
            .WithDescription("لكل بطاقة: required وreserved وconsumed وreleased وhold (المحجوز الآن) وmissing، مع الرصيد والمتاح. shortages وwarnings محسوبين الآن.");
}
