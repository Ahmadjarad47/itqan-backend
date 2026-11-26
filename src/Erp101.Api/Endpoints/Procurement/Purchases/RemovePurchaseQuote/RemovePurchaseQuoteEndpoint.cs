using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.RemovePurchaseQuote;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.RemovePurchaseQuote;

internal sealed class RemovePurchaseQuoteEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete(
                "purchases/{id:guid}/quotes/{quoteId:guid}",
                async (Guid id, Guid quoteId, ISender sender, HttpContext http, CancellationToken ct) =>
                {
                    if (http.Request.ReadIfMatch(out var problem) is not { } version)
                    {
                        return problem!;
                    }

                    return (await sender.Send(new RemovePurchaseQuoteCommand(id, quoteId, version), ct)).ToETagResult(http.Response, p => p.Version);
                })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Remove a quotation (If-Match)")
            .WithDescription("Removing the chosen quote clears the request's supplier and unit price; its MCDM scores go with it. "
                + "Refused while the stage that relies on it is done (422 Purchase.StageBlocked).");
}
