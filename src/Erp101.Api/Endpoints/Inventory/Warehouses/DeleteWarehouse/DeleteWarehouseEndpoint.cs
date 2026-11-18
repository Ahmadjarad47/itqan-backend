using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Warehouses.Commands.DeleteWarehouse;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Warehouses.DeleteWarehouse;

internal sealed class DeleteWarehouseEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("warehouses/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteWarehouseCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.WarehousesManage)
            .WithTags(InventoryTags.Warehouses)
            .WithSummary("حذف مستودع (If-Match)")
            .WithDescription("فروعه بتطلع لأبوه. ما بينحذف إذا فيه رصيد أو إله حركات (409 Warehouse.HasStock).");
}
