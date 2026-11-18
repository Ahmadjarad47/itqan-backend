using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Materials.Commands.DeleteMaterial;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Materials.DeleteMaterial;

internal sealed class DeleteMaterialEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("materials/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteMaterialCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.InventoryManage)
            .WithTags(InventoryTags.Materials)
            .WithSummary("حذف بطاقة منتج (If-Match)")
            .WithDescription("بس البطاقة اللي ما إلها ولا حركة (409 Material.HasMovements).");
}
