using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Workstations.Queries.GetWorkstations;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Workstations.GetWorkstations;

internal sealed class GetWorkstationsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("workstations", async (ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetWorkstationsQuery(), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProductionView)
            .WithTags(ProductionTags.Workstations)
            .WithSummary("محطات العمل")
            .WithDescription("مرتّبة بالرمز، مع اسم القسم وعدد العمليات على كل محطة.");
}
