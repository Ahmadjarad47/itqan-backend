using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Materials.Commands.AddMaterialLocation;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Materials.AddMaterialLocation;

internal sealed class AddMaterialLocationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("materials/{id:guid}/locations", async (Guid id, AddMaterialLocationRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new AddMaterialLocationCommand(id, r.WarehouseId, r.ShelfId, version), ct))
                    .ToETagResult(http.Response, m => m.Version);
            })
            .RequireAuthorization(Permissions.InventoryManage)
            .WithTags(InventoryTags.Materials)
            .WithSummary("تعيين مكان تخزين للبطاقة (If-Match)")
            .WithDescription("مكان فاضي (رصيده صفر). الرف لازم يكون تابع للمستودع.");
}
