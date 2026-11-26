using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.UpdatePurchaseQuote;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.UpdatePurchaseQuote;

internal sealed class UpdatePurchaseQuoteEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut(
                "purchases/{id:guid}/quotes/{quoteId:guid}",
                async (Guid id, Guid quoteId, UpdatePurchaseQuoteRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
                {
                    if (http.Request.ReadIfMatch(out var problem) is not { } version)
                    {
                        return problem!;
                    }

                    return (await sender.Send(new UpdatePurchaseQuoteCommand(id, quoteId, r.ToInput(), version), ct)).ToETagResult(http.Response, p => p.Version);
                })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Update a quotation (If-Match)")
            .WithDescription("Editing the chosen quote's price updates the request's unit price. The quote's supplier never changes.");
}
