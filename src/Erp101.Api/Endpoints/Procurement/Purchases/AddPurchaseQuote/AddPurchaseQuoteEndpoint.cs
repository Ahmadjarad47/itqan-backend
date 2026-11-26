using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Purchases.Commands.AddPurchaseQuote;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.AddPurchaseQuote;

internal sealed class AddPurchaseQuoteEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("purchases/{id:guid}/quotes", async (Guid id, AddPurchaseQuoteRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                var command = new AddPurchaseQuoteCommand(id, r.SupplierId, r.ToInput(), version);
                return (await sender.Send(command, ct)).ToCreatedETagResult(http.Response, p => p.Version, p => $"/api/v1/purchases/{p.Id}");
            })
            .RequireAuthorization(Permissions.ProcurementManage)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Add a supplier's quotation (If-Match)")
            .WithDescription("Marks that supplier's contacts as replied. Returns the whole request; the new quote is the last of quotes. "
                + "total = unitPrice × the request's quantity + shippingCost.");
}
