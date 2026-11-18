using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Materials.Commands.CreateMaterial;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Materials.CreateMaterial;

internal sealed class CreateMaterialEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("materials", async (CreateMaterialRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
            {
                var command = new CreateMaterialCommand(
                    r.Code,
                    r.Name,
                    r.Kind,
                    r.Unit,
                    r.MinStock,
                    r.MaxStock,
                    r.CategoryId,
                    r.NatureId,
                    r.CostMethod,
                    r.MarginType,
                    r.MarginValue,
                    r.Notes ?? string.Empty,
                    r.UnitCost,
                    r.Opening ?? [],
                    r.Storage ?? []);
                return (await sender.Send(command, ct)).ToCreatedETagResult(response, m => m.Version, m => $"/api/v1/materials/{m.Id}");
            })
            .RequireAuthorization(Permissions.InventoryManage)
            .WithTags(InventoryTags.Materials)
            .WithSummary("إنشاء بطاقة منتج")
            .WithDescription("بدون code الخادم بيقترح واحد. kind: raw | consumable | purchased. costMethod: fifo | average. marginType: amount | percent. "
                + "opening: [{ warehouseId, shelfId?, quantity, unitCost, expiryDate? }] رصيد افتتاحي. storage: [{ warehouseId, shelfId? }] أماكن فاضية.");
}
