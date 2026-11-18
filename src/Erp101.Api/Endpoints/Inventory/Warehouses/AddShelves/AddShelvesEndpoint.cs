using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Warehouses.Commands.AddShelves;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Warehouses.AddShelves;

internal sealed class AddShelvesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("warehouses/{id:guid}/shelves", async (Guid id, AddShelvesRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new AddShelvesCommand(id, r.Code, r.Name, r.Prefix, r.Count, version), ct))
                    .ToETagResult(http.Response, w => w.Version);
            })
            .RequireAuthorization(Permissions.WarehousesManage)
            .WithTags(InventoryTags.Warehouses)
            .WithSummary("إضافة رف أو مجموعة رفوف (If-Match تبع المستودع)")
            .WithDescription("رف واحد: { code, name }. مجموعة: { prefix, count } ← PREFIX-01، -02… بعد الموجود (1–50). بيرجّع المستودع مع ETag جديد.");
}
