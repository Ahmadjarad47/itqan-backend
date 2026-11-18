using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Warehouses.Commands.UpdateWarehouse;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Warehouses.UpdateWarehouse;

internal sealed class UpdateWarehouseEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("warehouses/{id:guid}", async (Guid id, UpdateWarehouseRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                var command = new UpdateWarehouseCommand(
                    id, r.Code, r.Name, r.Address ?? string.Empty, r.Phones ?? string.Empty, r.ManagerId, r.ParentId, version);
                return (await sender.Send(command, ct)).ToETagResult(http.Response, w => w.Version);
            })
            .RequireAuthorization(Permissions.WarehousesManage)
            .WithTags(InventoryTags.Warehouses)
            .WithSummary("تعديل مستودع (If-Match)")
            .WithDescription("المستودع ما بيصير تابع لنفسه ولا لحدا من فروعه (422 Warehouse.CircularParent).");
}
