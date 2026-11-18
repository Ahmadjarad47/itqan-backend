using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Materials.Queries.GetSuggestedMaterialCode;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Materials.GetSuggestedMaterialCode;

internal sealed class GetSuggestedMaterialCodeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("materials/suggested-code", async (ISender sender, CancellationToken ct, Guid? categoryId = null, Guid? natureId = null) =>
                (await sender.Send(new GetSuggestedMaterialCodeQuery(categoryId, natureId), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.InventoryManage)
            .WithTags(InventoryTags.Materials)
            .WithSummary("الرمز المقترح لبطاقة جديدة")
            .WithDescription("<رمز الفئة>-<رمز التصنيف>-0001 بأول رقم فاضي، وITM-0001 بدونهم.");
}
