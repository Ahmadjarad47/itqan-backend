using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Materials.Queries.GetSimilarMaterials;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Materials.GetSimilarMaterials;

internal sealed class GetSimilarMaterialsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("materials/similar", async (ISender sender, CancellationToken ct, string text = "") =>
                (await sender.Send(new GetSimilarMaterialsQuery(text), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(InventoryTags.Materials)
            .WithSummary("فحص التكرار: بطاقات اسمها شبيه")
            .WithDescription("?text=… بيرجع لحد 10 بطاقات score ≥ 0.5، الأقرب أول. بيتجاهل التشكيل ويوحّد الألف والتاء المربوطة والياء.");
}
