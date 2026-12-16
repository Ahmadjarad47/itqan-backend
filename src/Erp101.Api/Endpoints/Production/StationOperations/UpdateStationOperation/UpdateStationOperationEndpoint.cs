using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.StationOperations.Commands.UpdateStationOperation;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.StationOperations.UpdateStationOperation;

internal sealed class UpdateStationOperationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("station-operations/{id:guid}", async (Guid id, UpdateStationOperationRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new UpdateStationOperationCommand(id, r.WorkstationId, r.Name, r.SetupMinutes, r.RunMinutesPerUnit, version), ct))
                    .ToETagResult(http.Response, o => o.Version);
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.StationOperations)
            .WithSummary("تعديل عملية محطة (If-Match)")
            .WithDescription("محطة تانية بتنقل العملية لآخر قائمتها. الاسم فريد داخل المحطة (المحطة الجديدة عند النقل): 409 StationOperation.NameTaken.");
}
