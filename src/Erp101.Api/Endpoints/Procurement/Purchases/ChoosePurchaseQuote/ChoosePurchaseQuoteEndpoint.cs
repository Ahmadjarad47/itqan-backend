using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.ChoosePurchaseQuote;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.ChoosePurchaseQuote;

internal sealed class ChoosePurchaseQuoteEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost(
                "purchases/{id:guid}/quotes/{quoteId:guid}/choose",
                async (Guid id, Guid quoteId, ISender sender, HttpContext http, CancellationToken ct) =>
                {
                    if (http.Request.ReadIfMatch(out var problem) is not { } version)
                    {
                        return problem!;
                    }

                    return (await sender.Send(new ChoosePurchaseQuoteCommand(id, quoteId, version), ct)).ToETagResult(http.Response, p => p.Version);
                })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Choose the winning quotation (If-Match)")
            .WithDescription("Sets the request's supplier and unit price from the quote (chosenQuoteId marks it). Needed before the mcdm-decision stage.");
}
