using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.SetAwardEta;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.SetAwardEta;

internal sealed class SetAwardEtaEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut(
                "purchases/{id:guid}/awards/{awardId:guid}/eta",
                async (Guid id, Guid awardId, SetAwardEtaRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
                {
                    if (http.Request.ReadIfMatch(out var problem) is not { } version)
                    {
                        return problem!;
                    }

                    var command = new SetAwardEtaCommand(id, awardId, r.Eta, r.RevisedEta, r.Reason, version);
                    return (await sender.Send(command, ct)).ToETagResult(http.Response, p => p.Version);
                })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Set one supplier's delivery dates (If-Match)")
            .WithDescription("eta is fixed once lead-time is done (422 Purchase.EtaLocked). Every change of revisedEta needs a reason (400 Purchase.EtaReasonRequired) and is listed in etaRevisions. Delay is measured against revisedEta ?? eta.");
}
