using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.ProjectModels.Queries.GetSerialUnitItems;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.ProjectModels.GetSerialUnitItems;

internal sealed class GetSerialUnitItemsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("serial-units/{id:guid}/items", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetSerialUnitItemsQuery(id), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProjectsView)
            .WithTags(OrganizationTags.Models)
            .WithSummary("قطع المنظومة بأكوادها")
            .WithDescription("partCode محسوب من التهيئة ورقم الوحدة: <كود المكوّن>_v<الإصدار>_<رقم الوحدة> (ATL144_v2_3)، وللمكوّن الثابت <الكود>_<رقم الوحدة>.");
}
