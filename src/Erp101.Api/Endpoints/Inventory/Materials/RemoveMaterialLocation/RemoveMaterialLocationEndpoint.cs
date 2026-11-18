using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Materials.Commands.RemoveMaterialLocation;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Materials.RemoveMaterialLocation;

internal sealed class RemoveMaterialLocationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("materials/{id:guid}/locations", async (
                    Guid id, ISender sender, HttpContext http, CancellationToken ct, Guid warehouseId, Guid? shelfId = null) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new RemoveMaterialLocationCommand(id, warehouseId, shelfId, version), ct))
                    .ToETagResult(http.Response, m => m.Version);
            })
            .RequireAuthorization(Permissions.InventoryManage)
            .WithTags(InventoryTags.Materials)
            .WithSummary("إزالة مكان تخزين فاضي (If-Match)")
            .WithDescription("?warehouseId=&shelfId=. المكان اللي فيه رصيد ما بينشال (409 Material.LocationNotEmpty).");
}
