using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.CatalogOptions.Commands.UpdateCatalogOption;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.CatalogOptions.UpdateCatalogOption;

internal sealed class UpdateCatalogOptionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("catalog-options/{id:guid}", async (Guid id, UpdateCatalogOptionRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new UpdateCatalogOptionCommand(id, r.Name, r.Code, version), ct)).ToETagResult(http.Response, o => o.Version);
            })
            .RequireAuthorization(Permissions.WarehousesManage)
            .WithTags(InventoryTags.Options)
            .WithSummary("تعديل خيار (If-Match)")
            .WithDescription("رموز البطاقات الموجودة ما بتتغيّر.");
}
