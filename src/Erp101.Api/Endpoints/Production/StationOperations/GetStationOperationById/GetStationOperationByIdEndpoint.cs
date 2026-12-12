using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.StationOperations.Queries.GetStationOperationById;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.StationOperations.GetStationOperationById;

internal sealed class GetStationOperationByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("station-operations/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetStationOperationByIdQuery(id), ct)).ToETagResult(response, o => o.Version))
            .RequireAuthorization(Permissions.ProductionView)
            .WithTags(ProductionTags.StationOperations)
            .WithSummary("عملية محطة (ETag)");
}
