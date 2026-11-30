using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.SetAwardQuality;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.SetAwardQuality;

internal sealed class SetAwardQualityEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut(
                "purchases/{id:guid}/awards/{awardId:guid}/quality",
                async (Guid id, Guid awardId, SetAwardQualityRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
                {
                    if (http.Request.ReadIfMatch(out var problem) is not { } version)
                    {
                        return problem!;
                    }

                    var command = new SetAwardQualityCommand(id, awardId, r.Result, r.Date, r.Note, r.CorrectiveAction, version);
                    return (await sender.Send(command, ct)).ToETagResult(http.Response, p => p.Version);
                })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Record the quality check of one supplier's goods (If-Match)")
            .WithDescription("Needs the arrival unless the delivered stage was skipped. result: passed | failed | null (clears it); failed needs a correctiveAction.");
}
