using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.StationOperations.Commands.MoveStationOperation;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.StationOperations.MoveStationOperation;

internal sealed class MoveStationOperationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("station-operations/{id:guid}/move", async (Guid id, MoveStationOperationRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new MoveStationOperationCommand(id, r.Step, version), ct)).ToETagResult(http.Response, o => o.Version);
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.StationOperations)
            .WithSummary("تحريك عملية محطة خطوة (If-Match)")
            .WithDescription("step: -1 لفوق، 1 لتحت؛ بتبدّل مكانها مع جارتها. بطرف القائمة ما بيتغيّر شي.");
}
