using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.CatalogOptions.Commands.DeleteCatalogOption;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.CatalogOptions.DeleteCatalogOption;

internal sealed class DeleteCatalogOptionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("catalog-options/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteCatalogOptionCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.WarehousesManage)
            .WithTags(InventoryTags.Options)
            .WithSummary("حذف خيار (If-Match)")
            .WithDescription("الخيار المستعمل ببطاقات ما بينحذف (409 CatalogOption.InUse مع العدد).");
}
