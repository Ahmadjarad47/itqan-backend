using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.StationOperations.Queries.GetStationOperations;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.StationOperations.GetStationOperations;

internal sealed class GetStationOperationsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("station-operations", async (Guid? workstationId, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetStationOperationsQuery(workstationId), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.ProductionView)
            .WithTags(ProductionTags.StationOperations)
            .WithSummary("عمليات المحطات")
            .WithDescription("كل العمليات مع محطتها (رمز واسم)، مرتّبة برمز المحطة ثم الترتيب. ?workstationId= لمحطة وحدة (part 21).");
}
