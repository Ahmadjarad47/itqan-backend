using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Warehouses.Commands.UpdateShelf;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Warehouses.UpdateShelf;

internal sealed class UpdateShelfEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("warehouses/{id:guid}/shelves/{shelfId:guid}", async (
                    Guid id, Guid shelfId, UpdateShelfRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new UpdateShelfCommand(id, shelfId, r.Code, r.Name ?? string.Empty, version), ct))
                    .ToETagResult(http.Response, w => w.Version);
            })
            .RequireAuthorization(Permissions.WarehousesManage)
            .WithTags(InventoryTags.Warehouses)
            .WithSummary("تعديل رف (If-Match تبع المستودع)");
}
