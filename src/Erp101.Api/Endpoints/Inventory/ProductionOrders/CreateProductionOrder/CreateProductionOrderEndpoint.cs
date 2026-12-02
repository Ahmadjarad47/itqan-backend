using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.ProductionOrders.Commands.CreateProductionOrder;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.ProductionOrders.CreateProductionOrder;

internal sealed class CreateProductionOrderEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("projects/{id:guid}/production-orders", async (Guid id, CreateProductionOrderRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(
                        new CreateProductionOrderCommand(id, r.Selections ?? [], r.Quantity, r.Name, r.ContractRef ?? string.Empty, r.ContractDate), ct))
                    .ToCreatedETagResult(response, o => o.Version, o => $"/api/v1/production-orders/{o.Id}"))
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(InventoryTags.ProductionOrders)
            .WithSummary("توقيع عقد: أمر إنتاج مع حجز المواد")
            .WithDescription("selections لازم تكون كاملة ومتوافقة (422 Production.ConfigurationIncomplete / Production.Incompatible). quantity من 1 لـ 50، "
                + "contractRef وcontractDate إجباريين. بينعمل الموديل من التهيئة (أو بيُستعمل الموجود لنفس التهيئة) وبتنحجز المواد: المحجوز = الأقل بين المطلوب والمتاح (الرصيد − المحجوز). "
                + "النقص ما بيمنع: الرد فيه shortages وwarnings (تحت الحد الأدنى) وunchecked (قطع بلا بطاقة). الرقم WO-السنة-NNN.");
}
