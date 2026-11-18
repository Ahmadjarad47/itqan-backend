using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.CatalogOptions.Queries.GetCatalogOptions;
using Erp101.Domain.Inventory;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.CatalogOptions.GetCatalogOptions;

internal sealed class GetCatalogOptionsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("catalog-options", async (ISender sender, CancellationToken ct, string? list = null) =>
            {
                var parsed = KebabCaseEnum.ParseQuery<CatalogList>(list, nameof(list), out var problem);
                if (problem is not null)
                {
                    return problem;
                }

                return (await sender.Send(new GetCatalogOptionsQuery(parsed), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(InventoryTags.Options)
            .WithSummary("القوائم المنسدلة لبطاقة المنتج")
            .WithDescription("list: category (الفئة) | nature (التصنيف). بدونها بترجع القائمتين. مع عدد البطاقات اللي بتستعمل كل خيار.");
}
