using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.SetAwardArrival;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.SetAwardArrival;

internal sealed class SetAwardArrivalEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut(
                "purchases/{id:guid}/awards/{awardId:guid}/arrival",
                async (Guid id, Guid awardId, SetAwardArrivalRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
                {
                    if (http.Request.ReadIfMatch(out var problem) is not { } version)
                    {
                        return problem!;
                    }

                    var command = new SetAwardArrivalCommand(id, awardId, r.Date, r.Note, version);
                    return (await sender.Send(command, ct)).ToETagResult(http.Response, p => p.Version);
                })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Record when one supplier's goods arrived (If-Match)")
            .WithDescription("A null date clears it. When every award has arrived the delivered stage completes by itself.");
}
