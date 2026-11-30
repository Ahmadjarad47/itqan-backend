using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.SetAwardOrder;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.SetAwardOrder;

internal sealed class SetAwardOrderEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut(
                "purchases/{id:guid}/awards/{awardId:guid}/order",
                async (Guid id, Guid awardId, SetAwardOrderRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
                {
                    if (http.Request.ReadIfMatch(out var problem) is not { } version)
                    {
                        return problem!;
                    }

                    var command = new SetAwardOrderCommand(id, awardId, r.Date, r.Note, version);
                    return (await sender.Send(command, ct)).ToETagResult(http.Response, p => p.Version);
                })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Save one supplier's purchase order (If-Match)")
            .WithDescription("The first save gives the PO-<year>-NNN number, which never changes. Completing po-created numbers the awards still without one.");
}
