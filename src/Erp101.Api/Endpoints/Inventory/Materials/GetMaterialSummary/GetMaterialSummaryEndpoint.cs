using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialSummary;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Inventory.Materials.GetMaterialSummary;

internal sealed class GetMaterialSummaryEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("materials/summary", async (ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetMaterialSummaryQuery(), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.InventoryView)
            .WithTags(InventoryTags.Materials)
            .WithSummary("أرقام بطاقات المنتجات كلها")
            .WithDescription("عدد البطاقات وقيمة المخزون وعدد ما تحت الحد الأدنى وفوق الأقصى وبرصيد صفري، وعدد البطاقات لكل خيار تصنيف.");
}
