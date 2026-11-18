using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Warehouses.Commands.RemoveShelf;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Warehouses.RemoveShelf;

internal sealed class RemoveShelfEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("warehouses/{id:guid}/shelves/{shelfId:guid}", async (Guid id, Guid shelfId, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new RemoveShelfCommand(id, shelfId, version), ct)).ToETagResult(http.Response, w => w.Version);
            })
            .RequireAuthorization(Permissions.WarehousesManage)
            .WithTags(InventoryTags.Warehouses)
            .WithSummary("حذف رف (If-Match تبع المستودع)")
            .WithDescription("الرف اللي عليه رصيد أو إله حركات ما بينحذف (409 Shelf.HasStock). بيرجّع المستودع مع ETag جديد.");
}
