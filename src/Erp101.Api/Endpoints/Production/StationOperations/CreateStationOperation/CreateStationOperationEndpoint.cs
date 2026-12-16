using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.StationOperations.Commands.CreateStationOperation;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.StationOperations.CreateStationOperation;

internal sealed class CreateStationOperationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("station-operations", async (CreateStationOperationRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new CreateStationOperationCommand(r.WorkstationId, r.Name, r.SetupMinutes, r.RunMinutesPerUnit), ct))
                    .ToCreatedETagResult(response, o => o.Version, o => $"/api/v1/station-operations/{o.Id}"))
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.StationOperations)
            .WithSummary("إضافة عملية لمحطة")
            .WithDescription("بتنضاف بآخر قائمة المحطة. setupMinutes وrunMinutesPerUnit اختياريين (15 و30). محطة غير موجودة: 422 StationOperation.WorkstationNotFound. الاسم فريد داخل المحطة: 409 StationOperation.NameTaken.");
}
