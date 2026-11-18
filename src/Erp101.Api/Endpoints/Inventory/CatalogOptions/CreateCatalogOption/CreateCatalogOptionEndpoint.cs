using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.CatalogOptions.Commands.CreateCatalogOption;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.CatalogOptions.CreateCatalogOption;

internal sealed class CreateCatalogOptionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("catalog-options", async (CreateCatalogOptionRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new CreateCatalogOptionCommand(r.List, r.Name, r.Code), ct))
                    .ToCreatedETagResult(response, o => o.Version, o => $"/api/v1/catalog-options/{o.Id}"))
            .RequireAuthorization(Permissions.WarehousesManage)
            .WithTags(InventoryTags.Options)
            .WithSummary("إضافة خيار لقائمة")
            .WithDescription("list: category | nature. code حروف لاتينية وأرقام، فريد بالقائمة، وبيدخل برموز البطاقات (RAW-MEC-0001).");
}
