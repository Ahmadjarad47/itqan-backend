using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.ReceiveAward;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.ReceiveAward;

internal sealed class ReceiveAwardEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost(
                "purchases/{id:guid}/awards/{awardId:guid}/receive",
                async (Guid id, Guid awardId, ReceiveAwardRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
                {
                    if (http.Request.ReadIfMatch(out var problem) is not { } version)
                    {
                        return problem!;
                    }

                    var command = new ReceiveAwardCommand(id, awardId, r.Date, version);
                    return (await sender.Send(command, ct)).ToETagResult(http.Response, p => p.Version);
                })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Transfer one supplier's goods into the warehouse (If-Match)")
            .WithDescription("Brings the awarded quantity into stock at its quote price (supply request: its card; any other: the purchased card with the component code). Needs a destination warehouse and a passed quality check (or that stage skipped; a failed check always blocks). A received award is frozen; when all are received the request is.");
}
