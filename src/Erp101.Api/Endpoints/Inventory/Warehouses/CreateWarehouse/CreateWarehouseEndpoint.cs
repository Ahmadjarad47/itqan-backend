using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Warehouses.Commands.CreateWarehouse;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Warehouses.CreateWarehouse;

internal sealed class CreateWarehouseEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("warehouses", async (CreateWarehouseRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(
                        new CreateWarehouseCommand(r.Code, r.Name, r.Address ?? string.Empty, r.Phones ?? string.Empty, r.ManagerId, r.ParentId), ct))
                    .ToCreatedETagResult(response, w => w.Version, w => $"/api/v1/warehouses/{w.Id}"))
            .RequireAuthorization(Permissions.WarehousesManage)
            .WithTags(InventoryTags.Warehouses)
            .WithSummary("إضافة مستودع")
            .WithDescription("الرمز فريد. parentId اختياري (مستودع فرعي). managerId موظف (أمين المستودع).");
}
