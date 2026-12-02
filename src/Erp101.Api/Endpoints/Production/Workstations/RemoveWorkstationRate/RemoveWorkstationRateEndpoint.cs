using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Workstations.Commands.RemoveWorkstationRate;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Workstations.RemoveWorkstationRate;

internal sealed class RemoveWorkstationRateEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("workstations/{id:guid}/rates/{rateId:guid}", async (Guid id, Guid rateId, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new RemoveWorkstationRateCommand(id, rateId, version), ct)).ToETagResult(http.Response, w => w.Version);
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Workstations)
            .WithSummary("حذف سعر لسا ما سرى (If-Match)")
            .WithDescription("السعر الساري أو اللي مرّ تاريخه ما بينحذف (422 Workstation.RateLocked).");
}
