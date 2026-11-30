using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.SetPurchaseAwards;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.SetPurchaseAwards;

internal sealed class SetPurchaseAwardsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut(
                "purchases/{id:guid}/awards",
                async (Guid id, SetPurchaseAwardsRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
                {
                    if (http.Request.ReadIfMatch(out var problem) is not { } version)
                    {
                        return problem!;
                    }

                    var command = new SetPurchaseAwardsCommand(id, r.Awards ?? [], version);
                    return (await sender.Send(command, ct)).ToETagResult(http.Response, p => p.Version);
                })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Award the request to one or more quotes (If-Match)")
            .WithDescription("Send the whole list [{ quoteId, quantity }]; quotes left out lose their award. 0 < quantity <= the offered quantity and the sum <= the requested quantity (422 Purchase.AwardQuantity); uncoveredQuantity reports the rest. Locked while the po-created stage is done (422 Purchase.OrderIssued). Needed before mcdm-decision.");
}
