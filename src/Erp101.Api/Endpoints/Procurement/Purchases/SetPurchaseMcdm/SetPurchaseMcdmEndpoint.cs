using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.SetPurchaseMcdm;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.SetPurchaseMcdm;

internal sealed class SetPurchaseMcdmEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("purchases/{id:guid}/mcdm", async (Guid id, SetPurchaseMcdmRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                var command = new SetPurchaseMcdmCommand(id, r.Criteria ?? [], r.Scores ?? new Dictionary<Guid, IReadOnlyDictionary<string, int>>(), version);
                return (await sender.Send(command, ct)).ToETagResult(http.Response, p => p.Version);
            })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Set the decision matrix (If-Match)")
            .WithDescription("criteria: [{ id, name, weight }] (weight above zero, normalised); scores: { quoteId: { criterionId: 0..10 } } (whole numbers). "
                + "Each quote's weighted score (0..100) and rank come back in mcdm.results. Defaults: price 35, quality 30, delivery 20, reliability 15.");
}
