using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Workstations.Queries.GetWorkstationById;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Workstations.GetWorkstationById;

internal sealed class GetWorkstationByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("workstations/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetWorkstationByIdQuery(id), ct)).ToETagResult(response, w => w.Version))
            .RequireAuthorization(Permissions.ProductionView)
            .WithTags(ProductionTags.Workstations)
            .WithSummary("محطة عمل واحدة (يرجع ETag)");
}
